import { CurrencyPipe, DatePipe } from '@angular/common';
import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Order, Product } from '../../services/models';
import { StoreApiService } from '../../services/store-api.service';

@Component({
  selector: 'app-admin',
  imports: [CurrencyPipe, DatePipe, FormsModule],
  templateUrl: './admin.html',
  styleUrl: './admin.css',
})
export class Admin implements OnInit {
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
      error: () => this.error.set('Could not load products.')
    });
    this.api.allOrders().subscribe({
      next: orders => this.orders.set(orders),
      error: () => this.error.set('Could not load orders.')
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
        this.notice.set(this.editingId === null ? 'Product created.' : 'Product updated.');
        this.resetForm();
        this.api.managedProducts().subscribe(products => this.products.set(products));
      },
      error: response => {
        this.busy.set(false);
        this.error.set(response.error?.message ?? 'Could not save product.');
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
    if (!window.confirm(`Remove "${product.name}" from the storefront?`)) return;
    this.api.deleteProduct(product.id).subscribe({
      next: () => {
        this.notice.set('Product removed from the storefront.');
        this.api.managedProducts().subscribe({
          next: products => this.products.set(products),
          error: response => this.error.set(response.error?.message ?? 'Product removed, but the list could not refresh.')
        });
      },
      error: response => this.error.set(response.error?.message ?? 'Could not delete product.')
    });
  }

  restoreProduct(product: Product): void {
    this.api.restoreProduct(product.id).subscribe({
      next: () => {
        this.notice.set('Product restored to the storefront.');
        this.api.managedProducts().subscribe({
          next: products => this.products.set(products),
          error: response => this.error.set(response.error?.message ?? 'Product restored, but the list could not refresh.')
        });
      },
      error: response => this.error.set(response.error?.message ?? 'Could not restore product.')
    });
  }

  setStatus(order: Order, event: Event): void {
    const status = (event.target as HTMLSelectElement).value;
    this.api.updateOrderStatus(order.id, status).subscribe({
      next: () => {
        this.notice.set(`Order ${order.trackingNumber} updated.`);
        this.api.allOrders().subscribe(orders => this.orders.set(orders));
      },
      error: response => {
        this.error.set(response.error?.message ?? 'Could not update order status.');
        this.refresh();
      }
    });
  }

  nextStatus(order: Order): string | null {
    switch (order.status) {
      case 'Paid': return 'Processing';
      case 'Processing': return 'Shipped';
      case 'Shipped': return 'Delivered';
      default: return null;
    }
  }

  resetForm(): void {
    this.form = { name: '', description: '', imageUrl: '', price: 0, stock: 0 };
    this.editingId = null;
  }
}
