import api from "../api";
import type { ApiResponse, ApiResult } from "../shared/types/ApiResponse";
import type { Registration } from "../shared/types/EventTypes";

export const getMyRegistrations = async () =>
  (await api.get<ApiResponse<Registration[]>>("/registrations/mine")).data.data;

export const getAllRegistrations = async () =>
  (await api.get<ApiResponse<Registration[]>>("/registrations")).data.data;

export const createRegistration = async (ticketId: number, quantity: number) =>
  (await api.post<ApiResponse<Registration>>("/registrations", { ticketId, quantity })).data.data;

export const cancelRegistration = async (id: number) =>
  (await api.delete<ApiResult>(`/registrations/${id}`)).data;
