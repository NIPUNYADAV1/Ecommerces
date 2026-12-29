export interface Product {
  id: number;
  name: string;
  description: string;
  imageUrl: string;
  price: number;
  stock: number;
  isActive: boolean;
}

export type ProductInput = Pick<Product, 'name' | 'description' | 'imageUrl' | 'price' | 'stock'>;

export interface AuthResponse {
  token: string;
  name: string;
  email: string;
  role: string;
  expiresAt: string;
}

export interface CartItem {
  productId: number;
  name: string;
  imageUrl: string;
  unitPrice: number;
  quantity: number;
  subtotal: number;
}

export interface Cart {
  items: CartItem[];
  total: number;
}

export interface Order {
  id: number;
  trackingNumber: string;
  status: string;
  total: number;
  createdAt: string;
  items: OrderItem[];
}

export interface OrderItem {
  id: number;
  productName: string;
  unitPrice: number;
  quantity: number;
  status: string;
}

export interface PaymentOrder {
  keyId: string;
  razorpayOrderId: string;
  amount: number;
  currency: string;
}
