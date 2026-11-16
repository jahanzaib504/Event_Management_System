import type { User } from "./User";

export interface UserRoleRequest {
  roles: string[];
}

export interface ProfileRequest {
  fullName: string;
  phone: string | null;
}

export interface CreateRoleRequest {
  name: string;
  description: string | null;
}

export interface SetRolePermissionsRequest {
  permissionNames: string[];
}

export type AdminUser = User;
