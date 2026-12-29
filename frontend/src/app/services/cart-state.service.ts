import { HttpClient } from '@angular/common/http';
import { Injectable, inject, signal } from '@angular/core';
import { environment } from '../../environments/environment';
import { Cart } from './models';

@Injectable({ providedIn: 'root' })
export class CartStateService {
  private readonly http = inject(HttpClient);
  private revision = 0;
  readonly count = signal(0);
  readonly error = signal('');

  refresh(): void {
    const revision = ++this.revision;
    this.error.set('');
    this.http.get<Cart>(`${environment.apiUrl}/cart`).subscribe({
      next: cart => {
        if (revision === this.revision) this.setCart(cart);
      },
      error: response => {
        if (revision === this.revision) {
          this.error.set(response.error?.message ?? 'Could not refresh the cart count.');
        }
      }
    });
  }

  setCart(cart: Cart): void {
    this.revision++;
    this.count.set(cart.items.reduce((total, item) => total + item.quantity, 0));
    this.error.set('');
  }

  clear(): void {
    this.revision++;
    this.count.set(0);
    this.error.set('');
  }
}
