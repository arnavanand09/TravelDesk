import { HttpClientTestingModule } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';

import { TravelAdminService } from './travel-admin.service';

describe('TravelAdminService', () => {
  let service: TravelAdminService;

  beforeEach(() => {
    TestBed.configureTestingModule({
      imports: [HttpClientTestingModule]
    });
    service = TestBed.inject(TravelAdminService);
  });

  it('should be created', () => {
    expect(service).toBeTruthy();
  });
});
