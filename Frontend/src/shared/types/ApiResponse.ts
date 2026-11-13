
export interface ApiResponse<T> {
    success: boolean;
    data: T;
    message: string;
    statusCode: number;
}

export interface ApiResult {
    success: boolean;
    message: string;
    statusCode: number;
}