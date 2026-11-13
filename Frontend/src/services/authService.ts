import api from "../api";
import type { ApiResponse } from "../shared/types/ApiResponse";
import type { LoginRequest, LoginResponse, RegisterRequest, RegisterResponse } from "../features/auth/types/authTypes";

export const login = async (payload: LoginRequest): Promise<ApiResponse<LoginResponse>> =>
    (await api.post<ApiResponse<LoginResponse>>("/auth/login", payload)).data;

export const register = async (payload: RegisterRequest): Promise<ApiResponse<RegisterResponse>> =>
    (await api.post<ApiResponse<RegisterResponse>>("/auth/register", payload)).data;