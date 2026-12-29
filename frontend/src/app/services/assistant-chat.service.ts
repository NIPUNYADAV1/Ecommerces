import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../environments/environment';

export interface AssistantMessage {
  role: 'user' | 'assistant';
  content: string;
}

@Injectable({ providedIn: 'root' })
export class AssistantChatService {
  private readonly http = inject(HttpClient);

  send(messages: AssistantMessage[]): Observable<{ reply: string }> {
    return this.http.post<{ reply: string }>(`${environment.apiUrl}/chat`, { messages });
  }
}
