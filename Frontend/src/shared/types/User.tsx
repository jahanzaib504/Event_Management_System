export interface User{
    id: number;
    fullName: string;
    email: string;
    phone: string | null;
    createdAt: string;
    roles: string[];
}