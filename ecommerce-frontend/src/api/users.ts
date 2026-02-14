import client from './client';
import type {
    ApiResponse, PagedResult, UserDto, UpdateUserRoleDto,
    UpdateUserStatusDto, QueryParameters,
} from '../types';

export const usersApi = {
    getAll: (params?: QueryParameters) =>
        client.get<ApiResponse<PagedResult<UserDto>>>('/users', { params }).then((r) => r.data),

    getById: (id: string) =>
        client.get<ApiResponse<UserDto>>(`/users/${id}`).then((r) => r.data),

    updateStatus: (id: string, dto: UpdateUserStatusDto) =>
        client.put<ApiResponse<string>>(`/users/${id}/status`, dto).then((r) => r.data),

    updateRole: (id: string, dto: UpdateUserRoleDto) =>
        client.put<ApiResponse<string>>(`/users/${id}/role`, dto).then((r) => r.data),
};
