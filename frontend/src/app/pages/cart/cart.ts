import { CurrencyPipe } from '@angular/common';
import { Component, OnInit, inject, signal } from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import { Cart as CartModel, CartItem, Order, PaymentOrder } from '../../services/models';
import { CartStateService } from '../../services/cart-state.service';
import { RazorpayCheckoutService } from '../../services/razorpay-checkout.service';
import { StoreApiService } from '../../services/store-api.service';

@Component({
  selector: 'app-cart',
  imports: [CurrencyPipe, RouterLink],
  templateUrl: './cart.html',
  styleUrl: './cart.css',
})
export class Cart implements OnInit {
  private readonly api = inject(StoreApiService);
  private readonly cartState = inject(CartStateService);
  private readonly checkoutService = inject(RazorpayCheckoutService);
  private readonly router = inject(Router);
  cart = signal<CartModel>({ items: [], total: 0 });
  pendingOrder = signal<Order | null>(null);
  error = signal('');
  busy = signal(false);

  ngOnInit(): void {
    this.loadCart();
  }

  loadCart(): void {
    this.api.cart().subscribe({
      next: cart => {
        this.cart.set(cart);
        this.cartState.setCart(cart);
      },
      error: () => this.error.set('Could not load your cart.')
    });
  }

  update(item: CartItem, event: Event): void {
    const quantity = Number((event.target as HTMLInputElement).value);
    if (!Number.isInteger(quantity) || quantity < 1) return;
    this.api.updateCart(item.productId, quantity).subscribe({
      next: () => this.loadCart(),
      error: response => this.error.set(response.error?.message ?? 'Could not update quantity.')
    });
  }

  remove(productId: number): void {
    this.api.removeFromCart(productId).subscribe({
      next: () => this.loadCart(),
      error: () => this.error.set('Could not remove this item.')
    });
  }

  checkout(): void {
    this.busy.set(true);
    this.error.set('');
    this.api.placeOrder().subscribe({
      next: order => this.startPayment(order),
      error: response => {
        this.error.set(response.error?.message ?? 'Could not place your order.');
        this.busy.set(false);
      }
    });
  }

  private startPayment(order: Order): void {
    this.pendingOrder.set(order);
    this.cart.set({ items: [], total: 0 });
    this.cartState.clear();
    this.api.createPayment(order.id).subscribe({
      next: payment => void this.openPayment(order, payment),
      error: response => {
        this.error.set(response.error?.message ?? 'Order created, but payment could not be started.');
        this.busy.set(false);
        this.loadCart();
      }
    });
  }

  private async openPayment(order: Order, payment: PaymentOrder): Promise<void> {
    try {
      const response = await this.checkoutService.open(order, payment);
      this.api.verifyPayment(order.id, response.razorpay_payment_id, response.razorpay_signature)
        .subscribe({
          next: () => {
            this.busy.set(false);
            this.pendingOrder.set(null);
            this.loadCart();
            void this.router.navigateByUrl('/orders');
          },
          error: result => {
            this.error.set(result.error?.message ?? 'Payment was received but could not be verified. Contact support.');
            this.busy.set(false);
          }
        });
    } catch (error) {
      this.error.set(error instanceof Error ? error.message : 'Could not open the payment window.');
      this.busy.set(false);
    }
  }
}
