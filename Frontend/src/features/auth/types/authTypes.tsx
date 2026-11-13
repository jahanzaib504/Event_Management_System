import type { User } from "../../../shared/types/User"

export interface LoginRequest{
    email: string,
    password: string
}
export interface RegisterRequest{
    email: string,
    password: string,
    fullName: string
}

export interface LoginResponse{
    token: string,
    expiresAt: string,
    user: User,
    permissions: string[]
}

export interface RegisterResponse{
    token: string,
    expiresAt: string,
    user: User,
    permissions: string[]
}