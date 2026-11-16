import api from "../api";
import type { ApiResponse } from "../shared/types/ApiResponse";
import type { Permission, Role } from "../shared/types/EventTypes";
import type { CreateRoleRequest, SetRolePermissionsRequest } from "../shared/types/AdminTypes";

export const getRoles = async () =>
  (await api.get<ApiResponse<Role[]>>("/roles")).data.data;

export const getPermissions = async () =>
  (await api.get<ApiResponse<Permission[]>>("/roles/permissions")).data.data;

export const createRole = async (request: CreateRoleRequest) =>
  (await api.post<ApiResponse<Role>>("/roles", request)).data.data;

export const setRolePermissions = async (id: number, request: SetRolePermissionsRequest) =>
  (await api.put<ApiResponse<Role>>(`/roles/${id}/permissions`, request)).data.data;

export const deleteRole = async (id: number) =>
  api.delete(`/roles/${id}`);
