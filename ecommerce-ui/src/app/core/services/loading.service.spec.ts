import { describe, expect, it } from 'vitest';
import { LoadingService } from './loading.service';

describe('LoadingService', () => {
  it('should track concurrent requests and never go below zero', () => {
    const service = new LoadingService();

    expect(service.isLoading()).toBe(false);

    service.start();
    service.start();
    expect(service.activeRequests()).toBe(2);
    expect(service.isLoading()).toBe(true);

    service.stop();
    expect(service.activeRequests()).toBe(1);
    expect(service.isLoading()).toBe(true);

    service.stop();
    expect(service.activeRequests()).toBe(0);
    expect(service.isLoading()).toBe(false);

    service.stop();
    expect(service.activeRequests()).toBe(0);

    service.start();
    service.reset();
    expect(service.isLoading()).toBe(false);
  });
});
