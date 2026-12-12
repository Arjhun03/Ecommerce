import { describe, expect, it } from 'vitest';
import { NotificationService } from './notification.service';

describe('NotificationService', () => {
  it('should show error, success, and dismiss notifications', () => {
    const service = new NotificationService();

    expect(service.notification()).toBeNull();

    service.showError('Server failure');
    expect(service.notification()).toEqual({
      type: 'error',
      message: 'Server failure'
    });

    service.showSuccess('Order placed');
    expect(service.notification()).toEqual({
      type: 'success',
      message: 'Order placed'
    });

    service.dismiss();
    expect(service.notification()).toBeNull();
  });
});
