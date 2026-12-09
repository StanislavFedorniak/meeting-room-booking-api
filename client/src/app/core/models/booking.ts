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
  isMine: boolean;
}

export interface CreateBooking {
  roomId: number;
  title: string;
  start: string;
  end: string;
}
