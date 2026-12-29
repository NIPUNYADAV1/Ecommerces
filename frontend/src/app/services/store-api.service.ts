import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../environments/environment';
import { Cart, Order, OrderItem, PaymentOrder, Product, ProductInput } from './models';

@Injectable({ providedIn: 'root' })
export class StoreApiService {
  private readonly http = inject(HttpClient);
  private readonly base = environment.apiUrl;

  products(search = ''): Observable<Product[]> {
    const params = search ? new HttpParams().set('search', search) : undefined;
    return this.http.get<Product[]>(`${this.base}/products`, { params });
  }

  managedProducts(): Observable<Product[]> {
    return this.http.get<Product[]>(`${this.base}/products/manage`);
  }

  createProduct(product: ProductInput): Observable<void> {
    return this.http.post<void>(`${this.base}/products`, product);
  }

  updateProduct(id: number, product: ProductInput): Observable<void> {
    return this.http.put<void>(`${this.base}/products/${id}`, product);
  }

  restoreProduct(id: number): Observable<void> {
    return this.http.patch<void>(`${this.base}/products/${id}/restore`, {});
  }

  deleteProduct(id: number): Observable<void> {
    return this.http.delete<void>(`${this.base}/products/${id}`);
  }

  cart(): Observable<Cart> {
    return this.http.get<Cart>(`${this.base}/cart`);
  }

  addToCart(productId: number, quantity = 1): Observable<void> {
    return this.http.post<void>(`${this.base}/cart/items`, { productId, quantity });
  }

  updateCart(productId: number, quantity: number): Observable<void> {
    return this.http.put<void>(`${this.base}/cart/items/${productId}`, { quantity });
  }

  removeFromCart(productId: number): Observable<void> {
    return this.http.delete<void>(`${this.base}/cart/items/${productId}`);
  }

  placeOrder(): Observable<Order> {
    return this.http.post<Order>(`${this.base}/orders`, {});
  }

  orders(): Observable<Order[]> {
    return this.http.get<Order[]>(`${this.base}/orders`);
  }

  cancelOrder(orderId: number): Observable<void> {
    return this.http.delete<void>(`${this.base}/orders/${orderId}`);
  }

  allOrders(): Observable<Order[]> {
    return this.http.get<Order[]>(`${this.base}/orders/admin`);
  }

  sellerOrders(): Observable<Order[]> {
    return this.http.get<Order[]>(`${this.base}/orders/seller`);
  }

  updateSellerItemStatus(itemId: number, status: string): Observable<void> {
    return this.http.patch<void>(`${this.base}/orders/items/${itemId}/status`, { status });
  }

  createPayment(orderId: number): Observable<PaymentOrder> {
    return this.http.post<PaymentOrder>(`${this.base}/orders/${orderId}/payment`, {});
  }

  verifyPayment(orderId: number, razorpayPaymentId: string, razorpaySignature: string): Observable<unknown> {
    return this.http.post(`${this.base}/orders/verify-payment`, {
      orderId,
      razorpayPaymentId,
      razorpaySignature
    });
  }

  updateOrderStatus(orderId: number, status: string): Observable<void> {
    return this.http.patch<void>(`${this.base}/orders/${orderId}/status`, { status });
  }
}
