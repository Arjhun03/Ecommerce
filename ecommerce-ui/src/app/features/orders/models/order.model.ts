export type PaymentMethod = 'CashOnDelivery' | 'Upi' | 'Card';

export type OrderStatus =
  | 'Pending'
  | 'Confirmed'
  | 'Shipped'
  | 'Delivered'
  | 'Cancelled';

export interface CheckoutRequest {
  shippingFullName: string;
  shippingAddress: string;
  shippingCity: string;
  shippingPostalCode: string;
  shippingPhone: string;
  paymentMethod: PaymentMethod;
  upiId?: string | null;
  cardLastFour?: string | null;
  simulatePaymentFailure?: boolean;
  deliveryInstructions?: string[];
}

export interface OrderItem {
  orderItemId: number;
  productId: number;
  productName: string;
  imageUrl: string | null;
  quantity: number;
  unitPrice: number;
  subtotal: number;
}

export interface PaymentDetails {
  paymentId: number;
  amount: number;
  paymentMethod: PaymentMethod;
  paymentStatus: 'Pending' | 'Successful' | 'Failed' | 'Refunded';
  transactionReference: string | null;
  paymentDate: string | null;
}

export interface Order {
  orderId: number;
  userId: number;
  customerName: string;
  orderDate: string;
  totalAmount: number;
  status: OrderStatus;
  shippingFullName: string;
  shippingAddress: string;
  shippingCity: string;
  shippingPostalCode: string;
  shippingPhone: string;
  notes: string | null;
  items: OrderItem[];
  payment: PaymentDetails | null;
}
