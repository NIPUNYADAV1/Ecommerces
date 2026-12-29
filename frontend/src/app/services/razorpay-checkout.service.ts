import { Injectable } from '@angular/core';
import { Order, PaymentOrder } from './models';

export interface RazorpaySuccess {
  razorpay_payment_id: string;
  razorpay_signature: string;
}

interface RazorpayOptions {
  key: string;
  amount: number;
  currency: string;
  name: string;
  description: string;
  order_id: string;
  handler: (response: RazorpaySuccess) => void;
  modal: { ondismiss: () => void };
  theme: { color: string };
}

interface RazorpayInstance {
  open(): void;
  on(event: string, callback: (response: { error?: { description?: string } }) => void): void;
}

declare global {
  interface Window {
    Razorpay?: new (options: RazorpayOptions) => RazorpayInstance;
  }
}

@Injectable({ providedIn: 'root' })
export class RazorpayCheckoutService {
  private scriptPromise: Promise<void> | null = null;

  async open(order: Order, payment: PaymentOrder): Promise<RazorpaySuccess> {
    await this.loadScript();
    const Razorpay = window.Razorpay;
    if (!Razorpay) throw new Error('Razorpay checkout did not load.');

    return new Promise((resolve, reject) => {
      let completed = false;
      const instance = new Razorpay({
        key: payment.keyId,
        amount: payment.amount,
        currency: payment.currency,
        name: 'Marketplace',
        description: `Order ${order.trackingNumber}`,
        order_id: payment.razorpayOrderId,
        theme: { color: '#557a52' },
        handler: response => {
          completed = true;
          resolve(response);
        },
        modal: {
          ondismiss: () => {
            if (!completed) reject(new Error('Checkout was closed before payment completed.'));
          }
        }
      });
      instance.on('payment.failed', response => {
        reject(new Error(response.error?.description ?? 'Payment failed. Please try again.'));
      });
      instance.open();
    });
  }

  private loadScript(): Promise<void> {
    if (window.Razorpay) return Promise.resolve();
    if (this.scriptPromise) return this.scriptPromise;

    this.scriptPromise = new Promise((resolve, reject) => {
      const script = document.createElement('script');
      script.src = 'https://checkout.razorpay.com/v1/checkout.js';
      script.onload = () => resolve();
      script.onerror = () => {
        this.scriptPromise = null;
        reject(new Error('Could not load Razorpay checkout.'));
      };
      document.body.appendChild(script);
    });
    return this.scriptPromise;
  }
}
