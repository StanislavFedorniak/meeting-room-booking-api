export type BookingStatus =
  | 'PendingPayment'
  | 'Confirmed'
  | 'Cancelled'
  | 'PaymentFailed'
  | 'Expired';

export interface Booking {
  id: number;
  roomId: number;
  title: string;
  startUtc: string;
  endUtc: string;
  status: BookingStatus;
  createdAtUtc: string;
  cancelledAtUtc: string | null;
  paymentDueAtUtc: string | null;
  charge: BookingCharge | null;
  payment: BookingPayment | null;
  isMine: boolean;
}

export interface BookingCharge {
  priceEur: number;
  amount: number;
  currency: string;
  amountEur: number;
  exchangeRate: number;
  exchangeRateDate: string;
}

export type PaymentStatus = 'Pending' | 'Succeeded' | 'Failed' | 'RefundRequired';

export interface BookingPayment {
  provider: string;
  reference: string;
  status: PaymentStatus;
  checkoutUrl: string;
  completedAtUtc: string | null;
}

export type PaymentOutcome = 'Succeeded' | 'Failed';

export interface CreateBooking {
  roomId: number;
  title: string;
  start: string;
  end: string;
  amount: number | null;
  currency: string | null;
}
