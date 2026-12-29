import { Component, OnInit, inject, signal } from '@angular/core';
import { CurrencyPipe } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { AuthService } from '../../services/auth.service';
import { CartStateService } from '../../services/cart-state.service';
import { StoreApiService } from '../../services/store-api.service';
import { Product } from '../../services/models';

@Component({
  selector: 'app-catalog',
  imports: [CurrencyPipe, FormsModule, RouterLink],
  templateUrl: './catalog.html',
  styleUrl: './catalog.css',
})
export class Catalog implements OnInit {
  private readonly api = inject(StoreApiService);
  private readonly cartState = inject(CartStateService);
  readonly auth = inject(AuthService);
  private readonly starterImages: Record<string, string> = {
    'Everyday Ceramic Mug': 'https://images.unsplash.com/photo-1514228742587-6b1558fcca3d?auto=format&fit=crop&w=900&q=85',
    'Canvas Market Tote': 'https://images.unsplash.com/photo-1590874103328-eac38a683ce7?auto=format&fit=crop&w=900&q=85',
    'Linen Blend Throw': 'https://images.unsplash.com/photo-1600210492486-724fe5c67fb0?auto=format&fit=crop&w=900&q=85',
    'Glass Water Bottle': 'https://images.unsplash.com/photo-1602143407151-7111542de6e8?auto=format&fit=crop&w=900&q=85',
    'Desk Plant Planter': 'https://images.unsplash.com/photo-1485955900006-10f4d324d411?auto=format&fit=crop&w=900&q=85',
    'Soft Knit Cushion': 'https://images.unsplash.com/photo-1584100936595-c0654b55a2e2?auto=format&fit=crop&w=900&q=85'
  };
  products = signal<Product[]>([]);
  search = '';
  error = signal('');
  notice = signal('');
  loading = signal(true);

  ngOnInit(): void {
    this.loadProducts();
  }

  loadProducts(): void {
    this.loading.set(true);
    this.error.set('');
    this.api.products(this.search).subscribe({
      next: products => {
        this.products.set(products);
        this.loading.set(false);
      },
      error: () => {
        this.error.set('Could not load products. Check that the backend is running.');
        this.loading.set(false);
      }
    });
  }

  add(product: Product): void {
    this.notice.set('');
    this.api.addToCart(product.id).subscribe({
      next: () => {
        this.notice.set(`${product.name} added to your cart.`);
        this.cartState.refresh();
      },
      error: response => this.error.set(response.error?.message ?? 'Could not add this product to your cart.')
    });
  }

  imageFor(product: Product): string {
    return product.imageUrl || this.starterImages[product.name] || '';
  }
}
