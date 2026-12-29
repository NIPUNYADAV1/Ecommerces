import { CurrencyPipe, DatePipe } from '@angular/common';
import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Order, OrderItem, Product } from '../../services/models';
import { StoreApiService } from '../../services/store-api.service';

@Component({
  selector: 'app-seller-dashboard',
  imports: [CurrencyPipe, DatePipe, FormsModule],
  templateUrl: './seller.html',
  styleUrl: './seller.css',
})
export class SellerDashboard implements OnInit {
  private readonly api = inject(StoreApiService);
  products = signal<Product[]>([]);
  orders = signal<Order[]>([]);
  form = { name: '', description: '', imageUrl: '', price: 0, stock: 0 };
  editingId: number | null = null;
  error = signal('');
  notice = signal('');
  busy = signal(false);

  ngOnInit(): void {
    this.refresh();
  }

  refresh(): void {
    this.api.managedProducts().subscribe({
      next: products => this.products.set(products),
      error: response => this.error.set(response.error?.message ?? 'Could not load your listings.')
    });
    this.api.sellerOrders().subscribe({
      next: orders => this.orders.set(orders),
      error: response => this.error.set(response.error?.message ?? 'Could not load your orders.')
    });
  }

  saveProduct(): void {
    this.busy.set(true);
    this.error.set('');
    this.notice.set('');
    const request = this.editingId === null
      ? this.api.createProduct(this.form)
      : this.api.updateProduct(this.editingId, this.form);
    request.subscribe({
      next: () => {
        this.busy.set(false);
        this.notice.set(this.editingId === null ? 'Your product is now listed.' : 'Listing updated.');
        this.resetForm();
        this.api.managedProducts().subscribe({
          next: products => this.products.set(products),
          error: response => this.error.set(response.error?.message ?? 'Listing saved, but the list could not refresh.')
        });
      },
      error: response => {
        this.busy.set(false);
        this.error.set(response.error?.message ?? 'Could not save your listing.');
      }
    });
  }

  editProduct(product: Product): void {
    this.editingId = product.id;
    this.form = {
      name: product.name,
      description: product.description,
      imageUrl: product.imageUrl,
      price: product.price,
      stock: product.stock
    };
  }

  deleteProduct(product: Product): void {
    if (!window.confirm(`Remove "${product.name}" from your listings?`)) return;
    this.api.deleteProduct(product.id).subscribe({
      next: () => {
        this.notice.set('Listing removed.');
        this.api.managedProducts().subscribe({
          next: products => this.products.set(products),
          error: response => this.error.set(response.error?.message ?? 'Listing deleted, but the list could not refresh.')
        });
      },
      error: response => this.error.set(response.error?.message ?? 'Could not remove this listing.')
    });
  }

  restoreProduct(product: Product): void {
    this.api.restoreProduct(product.id).subscribe({
      next: () => {
        this.notice.set('Listing restored to the storefront.');
        this.api.managedProducts().subscribe({
          next: products => this.products.set(products),
          error: response => this.error.set(response.error?.message ?? 'Listing restored, but the list could not refresh.')
        });
      },
      error: response => this.error.set(response.error?.message ?? 'Could not restore this listing.')
    });
  }

  nextStatus(item: OrderItem): string | null {
    if (item.status === 'Packing') return 'OutForDelivery';
    if (item.status === 'OutForDelivery') return 'Delivered';
    return null;
  }

  advanceItem(item: OrderItem): void {
    const status = this.nextStatus(item);
    if (!status) return;
    this.api.updateSellerItemStatus(item.id, status).subscribe({
      next: () => {
        this.notice.set(`${item.productName} marked ${this.label(status).toLowerCase()}.`);
        this.api.sellerOrders().subscribe({
          next: orders => this.orders.set(orders),
          error: response => this.error.set(response.error?.message ?? 'Status updated, but orders could not refresh.')
        });
      },
      error: response => this.error.set(response.error?.message ?? 'Could not update fulfillment status.')
    });
  }

  label(status: string): string {
    return status === 'OutForDelivery' ? 'Out for delivery' : status;
  }

  canFulfill(order: Order): boolean {
    return ['Paid', 'Processing', 'Shipped'].includes(order.status);
  }

  resetForm(): void {
    this.form = { name: '', description: '', imageUrl: '', price: 0, stock: 0 };
    this.editingId = null;
  }
}
