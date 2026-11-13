export interface EventItem {
  id: number;
  organizerId: number;
  organizerName: string;
  categoryId: number;
  categoryName: string;
  title: string;
  description: string | null;
  location: string;
  startTime: string;
  endTime: string;
  status: string;
  tickets: Ticket[];
}

export interface EventRequest {
  title: string;
  description: string | null;
  location: string;
  categoryId: number;
  startTime: string;
  endTime: string;
}

export interface Ticket {
  id: number;
  eventId: number;
  name: string;
  price: number;
  quantityAvailable: number;
  salesStartTime: string | null;
  salesEndTime: string | null;
}

export interface TicketRequest {
  name: string;
  price: number;
  quantityAvailable: number;
  salesStartTime: string | null;
  salesEndTime: string | null;
}

export interface Category {
  id: number;
  name: string;
  description: string | null;
}

export interface Registration {
  id: number;
  userId: number;
  ticketId: number;
  eventId: number;
  eventTitle: string;
  ticketName: string;
  quantity: number;
  totalPrice: number;
  status: string;
  registrationDate: string;
}

export interface Role {
  id: number;
  name: string;
  description: string | null;
  isActive: boolean;
  permissions: string[];
}

export interface Permission {
  id: number;
  name: string;
  description: string | null;
}
