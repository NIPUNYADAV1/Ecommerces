import { Component, effect, inject } from '@angular/core';
import { RouterLink, RouterOutlet } from '@angular/router';
import { AuthService } from './services/auth.service';
import { CartStateService } from './services/cart-state.service';
import { ChatWidget } from './components/chat-widget/chat-widget';

@Component({
  selector: 'app-root',
  imports: [RouterLink, RouterOutlet, ChatWidget],
  templateUrl: './app.html',
  styleUrl: './app.css'
})
export class App {
  readonly auth = inject(AuthService);
  readonly cartState = inject(CartStateService);

  constructor() {
    effect(() => {
      if (this.auth.isLoggedIn()) {
        this.cartState.refresh();
      } else {
        this.cartState.clear();
      }
    });
  }
}
