import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { environment } from '../../environments/environment';
import { AssistantChatService } from './assistant-chat.service';

describe('AssistantChatService', () => {
  let service: AssistantChatService;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()]
    });
    service = TestBed.inject(AssistantChatService);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('posts the bounded conversation to the backend chat endpoint', () => {
    const messages = [{ role: 'user' as const, content: 'Show me a mug' }];
    service.send(messages).subscribe(response => expect(response.reply).toBe('Try our ceramic mug.'));

    const request = http.expectOne(`${environment.apiUrl}/chat`);
    expect(request.request.method).toBe('POST');
    expect(request.request.body).toEqual({ messages });
    request.flush({ reply: 'Try our ceramic mug.' });
  });
});
