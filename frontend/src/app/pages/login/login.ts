import { Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router } from '@angular/router';
import { AuthService } from '../../services/auth.service';

@Component({
  selector: 'app-login',
  imports: [FormsModule],
  templateUrl: './login.html',
  styleUrl: './login.css',
})
export class Login {
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);
  name = '';
  email = '';
  password = '';
  isRegistering = signal(false);
  accountRole: 'Customer' | 'Seller' = 'Customer';
  error = signal('');
  busy = signal(false);

  submit(): void {
    this.error.set('');
    this.busy.set(true);
    const request = this.isRegistering()
      ? this.auth.register(this.name, this.email, this.password, this.accountRole)
      : this.auth.login(this.email, this.password);
    request.subscribe({
      next: response => {
        this.busy.set(false);
        void this.router.navigateByUrl(response.role === 'Admin' ? '/admin' : response.role === 'Seller' ? '/seller' : '/');
      },
      error: response => {
        this.busy.set(false);
        this.error.set(response.error?.message ?? 'Sign in failed. Please try again.');
      }
    });
  }
}
