import client from './client';
import type { ApiResponse, AuthResponseDto, LoginDto, RegisterDto, RefreshTokenDto } from '../types';

export const authApi = {
    login: (dto: LoginDto) =>
        client.post<ApiResponse<AuthResponseDto>>('/auth/login', dto).then((r) => r.data),

    register: (dto: RegisterDto) =>
        client.post<ApiResponse<AuthResponseDto>>('/auth/register', dto).then((r) => r.data),

    refreshToken: (dto: RefreshTokenDto) =>
        client.post<ApiResponse<AuthResponseDto>>('/auth/refresh-token', dto).then((r) => r.data),

    revoke: () =>
        client.post<ApiResponse<string>>('/auth/revoke').then((r) => r.data),
};
