import { TestBed } from '@angular/core/testing';
import { HttpClientTestingModule, HttpTestingController } from '@angular/common/http/testing';

import { ChatService } from './chat.service';

describe('ChatService', () => {
  let service: ChatService;
  let httpTestingController: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      imports: [HttpClientTestingModule],
      providers: [ChatService]
    });
    service = TestBed.inject(ChatService);
    httpTestingController = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    httpTestingController.verify(); // Ensure that there are no outstanding requests
  });

  it('should be created', () => {
    expect(service).toBeTruthy();
  });

  it('should send a message and return a reply', () => {
    const testMessage = 'Hello bot';
    const testReply = 'Hello user';

    service.sendMessage(testMessage).subscribe(response => {
      expect(response).toEqual({ reply: testReply });
    });

    const req = httpTestingController.expectOne(`${(service as any).apiUrl}`);
    expect(req.request.method).toEqual('POST');
    expect(req.request.body).toEqual({ message: testMessage });

    req.flush({ reply: testReply });
  });
});
