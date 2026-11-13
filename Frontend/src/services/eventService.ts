import api from "../api";
import type { ApiResponse, ApiResult } from "../shared/types/ApiResponse";
import type { Category, EventItem, EventRequest, Ticket, TicketRequest } from "../shared/types/EventTypes";

export interface EventSearch {
  search?: string;
  categoryId?: number;
  page?: number;
  pageSize?: number;
}

export const browseEvents = async (filters: EventSearch = {}) =>
  (await api.get<ApiResponse<EventItem[]>>("/events", { params: filters })).data.data;

export const getEvent = async (id: number) =>
  (await api.get<ApiResponse<EventItem>>(`/events/${id}`)).data.data;

export const getEventTickets = async (id: number) =>
  (await api.get<ApiResponse<Ticket[]>>(`/events/${id}/tickets`)).data.data;

export const getManagedEvents = async () =>
  (await api.get<ApiResponse<EventItem[]>>("/events/managed")).data.data;

export const saveEvent = async (event: EventRequest, id?: number) =>
  id
    ? (await api.put<ApiResponse<EventItem>>(`/events/${id}`, event)).data.data
    : (await api.post<ApiResponse<EventItem>>("/events", event)).data.data;

export const updateEventStatus = async (id: number, status: string) =>
  (await api.patch<ApiResponse<EventItem>>(`/events/${id}/status`, { status })).data.data;

export const deleteEvent = async (id: number) =>
  (await api.delete<ApiResult>(`/events/${id}`)).data;

export const saveTicket = async (eventId: number, ticket: TicketRequest, ticketId?: number) =>
  ticketId
    ? (await api.put<ApiResponse<Ticket>>(`/events/${eventId}/tickets/${ticketId}`, ticket)).data.data
    : (await api.post<ApiResponse<Ticket>>(`/events/${eventId}/tickets`, ticket)).data.data;

export const deleteTicket = async (eventId: number, ticketId: number) =>
  (await api.delete<ApiResult>(`/events/${eventId}/tickets/${ticketId}`)).data;

export const getCategories = async () =>
  (await api.get<ApiResponse<Category[]>>("/categories")).data.data;

export const saveCategory = async (category: Omit<Category, "id">, id?: number) =>
  id
    ? (await api.put<ApiResponse<Category>>(`/categories/${id}`, category)).data.data
    : (await api.post<ApiResponse<Category>>("/categories", category)).data.data;

export const deleteCategory = async (id: number) =>
  (await api.delete<ApiResult>(`/categories/${id}`)).data;
