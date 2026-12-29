import { CurrencyPipe, DatePipe } from '@angular/common';
import { Component, OnInit, inject, signal } from '@angular/core';
import { Order } from '../../services/models';
import { RazorpayCheckoutService } from '../../services/razorpay-checkout.service';
import { StoreApiService } from '../../services/store-api.service';

@Component({
  selector: 'app-orders',
  imports: [CurrencyPipe, DatePipe],
  templateUrl: './orders.html',
  styleUrl: './orders.css',
})
export class Orders implements OnInit {
  private readonly api = inject(StoreApiService);
  private readonly checkoutService = inject(RazorpayCheckoutService);
  orders = signal<Order[]>([]);
  error = signal('');
  loading = signal(true);
  busyOrderId = signal<number | null>(null);

  ngOnInit(): void {
    this.api.orders().subscribe({
      next: orders => {
        this.orders.set(orders);
        this.loading.set(false);
      },
      error: () => {
        this.error.set('Could not load your orders.');
        this.loading.set(false);
      }
    });
  }

  pay(order: Order): void {
    this.error.set('');
    this.busyOrderId.set(order.id);
    this.api.createPayment(order.id).subscribe({
      next: payment => {
        void this.checkoutService.open(order, payment).then(response => {
          this.api.verifyPayment(order.id, response.razorpay_payment_id, response.razorpay_signature)
            .subscribe({
              next: () => {
                this.busyOrderId.set(null);
                this.refresh();
              },
              error: result => {
                this.error.set(result.error?.message ?? 'Payment was received but could not be verified.');
                this.busyOrderId.set(null);
              }
            });
        }).catch(error => {
          this.error.set(error instanceof Error ? error.message : 'Could not open payment checkout.');
          this.busyOrderId.set(null);
        });
      },
      error: response => {
        this.error.set(response.error?.message ?? 'Could not start payment.');
        this.busyOrderId.set(null);
      }
    });
  }

  cancel(order: Order): void {
    if (!window.confirm(`Cancel unpaid order ${order.trackingNumber}?`)) return;
    this.api.cancelOrder(order.id).subscribe({
      next: () => this.refresh(),
      error: response => this.error.set(response.error?.message ?? 'Could not cancel this order.')
    });
  }

  private refresh(): void {
    this.api.orders().subscribe({
      next: orders => this.orders.set(orders),
      error: () => this.error.set('Could not refresh your orders.')
    });
  }
}
