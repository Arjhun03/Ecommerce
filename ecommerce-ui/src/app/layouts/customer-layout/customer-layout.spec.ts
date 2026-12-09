import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { provideHttpClient } from '@angular/common/http';
import { provideHttpClientTesting } from '@angular/common/http/testing';
import { CustomerLayout } from './customer-layout';

describe('CustomerLayout', () => {
  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [CustomerLayout],
      providers: [
        provideRouter([]),
        provideHttpClient(),
        provideHttpClientTesting()
      ]
    }).compileComponents();
  });

  it('should create the customer layout', () => {
    const fixture = TestBed.createComponent(CustomerLayout);

    expect(fixture.componentInstance).toBeTruthy();
  });

  it('should display the E-Commerce logo', () => {
    const fixture = TestBed.createComponent(CustomerLayout);
    fixture.detectChanges();

    expect(fixture.nativeElement.textContent)
      .toContain('E-Commerce');
  });
});
