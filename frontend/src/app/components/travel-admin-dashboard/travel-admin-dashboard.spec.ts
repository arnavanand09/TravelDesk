import { ComponentFixture, TestBed } from '@angular/core/testing';
import { HttpClientTestingModule } from '@angular/common/http/testing';

import { TravelAdminDashboard } from './travel-admin-dashboard';

describe('TravelAdminDashboard', () => {
  let component: TravelAdminDashboard;
  let fixture: ComponentFixture<TravelAdminDashboard>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [TravelAdminDashboard, HttpClientTestingModule]
    })
    .compileComponents();

    fixture = TestBed.createComponent(TravelAdminDashboard);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });
});
