import api from "../api";
import type { ApiResponse } from "../shared/types/ApiResponse";
import type { ProfileRequest, UserRoleRequest } from "../shared/types/AdminTypes";
import type { User } from "../shared/types/User";

// Returns current user data
export const getMe = async (): Promise<ApiResponse<User>> => {
    return (await api.get<ApiResponse<User>>("/users/me")).data;
};

export const updateMyProfile = async (request: ProfileRequest) =>
    (await api.put<ApiResponse<User>>("/users/me", request)).data.data;

export const getUsers = async () =>
    (await api.get<ApiResponse<User[]>>("/users")).data.data;

export const updateUserRoles = async (id: number, request: UserRoleRequest) =>
    (await api.patch<ApiResponse<User>>(`/users/${id}/role`, request)).data.data;
