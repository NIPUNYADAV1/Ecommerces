import { Routes } from '@angular/router';
import { Admin } from './pages/admin/admin';
import { Cart } from './pages/cart/cart';
import { Catalog } from './pages/catalog/catalog';
import { Login } from './pages/login/login';
import { Orders } from './pages/orders/orders';
import { SellerDashboard } from './pages/seller/seller';
import { adminGuard, sellerGuard } from './services/auth.guard';

export const routes: Routes = [
  { path: '', component: Catalog },
  { path: 'login', component: Login },
  { path: 'cart', component: Cart },
  { path: 'orders', component: Orders },
  { path: 'seller', component: SellerDashboard, canActivate: [sellerGuard] },
  { path: 'admin', component: Admin, canActivate: [adminGuard] },
  { path: '**', redirectTo: '' }
];
