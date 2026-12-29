import { Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { AssistantChatService, AssistantMessage } from '../../services/assistant-chat.service';

@Component({
  selector: 'app-chat-widget',
  imports: [FormsModule],
  templateUrl: './chat-widget.html',
  styleUrl: './chat-widget.css'
})
export class ChatWidget {
  private readonly chat = inject(AssistantChatService);
  private requestGeneration = 0;
  readonly isOpen = signal(false);
  readonly messages = signal<AssistantMessage[]>([]);
  readonly error = signal('');
  readonly busy = signal(false);
  draft = '';

  send(): void {
    const content = this.draft.trim();
    if (!content || this.busy()) return;

    this.error.set('');
    this.draft = '';
    const updated = [...this.messages(), { role: 'user' as const, content }].slice(-12);
    if (updated[0]?.role === 'assistant') updated.shift();
    this.messages.set(updated);
    this.busy.set(true);
    const requestGeneration = ++this.requestGeneration;

    this.chat.send(updated.slice(-12)).subscribe({
      next: response => {
        if (requestGeneration !== this.requestGeneration) return;
        this.messages.update(messages => [...messages, { role: 'assistant', content: response.reply }]);
        this.busy.set(false);
      },
      error: response => {
        if (requestGeneration !== this.requestGeneration) return;
        this.messages.update(messages => messages.slice(0, -1));
        this.draft = content;
        this.error.set(response.error?.message ?? 'The assistant could not respond. Please try again.');
        this.busy.set(false);
      }
    });
  }

  onEnter(event: KeyboardEvent): void {
    if (event.key === 'Enter' && !event.shiftKey) {
      event.preventDefault();
      this.send();
    }
  }

  clearChat(): void {
    this.requestGeneration++;
    this.messages.set([]);
    this.error.set('');
    this.busy.set(false);
  }
}
