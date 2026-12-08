export type BookingStatus = 'Active' | 'Cancelled';

export interface Booking {
  id: number;
  roomId: number;
  title: string;
  startUtc: string;
  endUtc: string;
  status: BookingStatus;
  createdAtUtc: string;
  cancelledAtUtc: string | null;
}

export interface CreateBooking {
  roomId: number;
  title: string;
  start: string;
  end: string;
}
