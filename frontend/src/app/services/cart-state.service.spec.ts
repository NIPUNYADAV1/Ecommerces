import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { environment } from '../../environments/environment';
import { CartStateService } from './cart-state.service';

describe('CartStateService', () => {
  let service: CartStateService;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()]
    });
    service = TestBed.inject(CartStateService);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('counts item quantities rather than distinct products', () => {
    service.setCart({
      items: [
        { productId: 1, name: 'Mug', imageUrl: '', unitPrice: 10, quantity: 2, subtotal: 20 },
        { productId: 2, name: 'Tote', imageUrl: '', unitPrice: 15, quantity: 1, subtotal: 15 }
      ],
      total: 35
    });

    expect(service.count()).toBe(3);
  });

  it('clears the badge when the user signs out', () => {
    service.setCart({
      items: [{ productId: 1, name: 'Mug', imageUrl: '', unitPrice: 10, quantity: 2, subtotal: 20 }],
      total: 20
    });

    service.clear();

    expect(service.count()).toBe(0);
  });

  it('ignores a cart response that arrives after sign-out', () => {
    service.refresh();
    service.clear();

    http.expectOne(`${environment.apiUrl}/cart`).flush({
      items: [{ productId: 1, name: 'Mug', imageUrl: '', unitPrice: 10, quantity: 2, subtotal: 20 }],
      total: 20
    });

    expect(service.count()).toBe(0);
  });
});
