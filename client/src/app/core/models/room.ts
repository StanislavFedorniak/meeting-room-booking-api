export interface Room {
  id: number;
  name: string;
  capacity: number;
  pricePerHourEur: number | null;
  isPaid: boolean;
}
