import client from './client';
import type { ApiResponse, SiteSettingDto, UpdateSettingsBatchDto } from '../types';

export const settingsApi = {
    getPublic: () =>
        client.get<ApiResponse<SiteSettingDto[]>>('/settings/public').then((r) => r.data),

    getAll: () =>
        client.get<ApiResponse<SiteSettingDto[]>>('/settings').then((r) => r.data),

    getByGroup: (group: string) =>
        client.get<ApiResponse<SiteSettingDto[]>>(`/settings/group/${group}`).then((r) => r.data),

    updateBatch: (dto: UpdateSettingsBatchDto) =>
        client.put<ApiResponse<string>>('/settings', dto).then((r) => r.data),
};
