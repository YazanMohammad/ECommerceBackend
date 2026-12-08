import { useEffect, useState } from 'react';
import toast from 'react-hot-toast';
import { usersApi } from '../../api/users';
import Pagination from '../../components/Pagination';
import type { UserDto } from '../../types';

export default function AdminUsers() {
    const [users, setUsers] = useState<UserDto[]>([]);
    const [page, setPage] = useState(1);
    const [totalPages, setTotalPages] = useState(1);
    const [loading, setLoading] = useState(true);

    const load = () => {
        setLoading(true);
        usersApi.getAll({ page, pageSize: 10 }).then((res) => {
            setUsers(res.data?.items ?? []);
            setTotalPages(res.data?.totalPages ?? 1);
        }).catch(() => { }).finally(() => setLoading(false));
    };
    useEffect(load, [page]);

    const toggleStatus = async (u: UserDto) => {
        try { await usersApi.updateStatus(u.id, { isActive: !u.isActive }); toast.success('Updated'); load(); }
        catch { toast.error('Failed'); }
    };

    const toggleAdmin = async (u: UserDto) => {
        const newRoles = u.roles.includes('Admin') ? u.roles.filter((r) => r !== 'Admin') : [...u.roles, 'Admin'];
        try { await usersApi.updateRole(u.id, { roles: newRoles }); toast.success('Updated'); load(); }
        catch { toast.error('Failed'); }
    };

    return (
        <div className="fade-in">
            <div className="admin-header"><h1>Users</h1></div>
            {loading ? <div className="loading-page"><div className="spinner" /></div> : (
                <>
                    <div className="table-container" tabIndex={0} role="region" aria-label="Users table">
                        <table>
                            <thead><tr><th>Name</th><th>Email</th><th>Roles</th><th>Status</th><th>Joined</th><th></th></tr></thead>
                            <tbody>
                                {users.map((u) => (
                                    <tr key={u.id}>
                                        <td style={{ fontWeight: 600 }}>{u.fullName}</td>
                                        <td>{u.email}</td>
                                        <td>{u.roles.map((r) => <span key={r} className="badge badge-info" style={{ marginRight: 4 }}>{r}</span>)}</td>
                                        <td><span className={`badge ${u.isActive ? 'badge-success' : 'badge-danger'}`}>{u.isActive ? 'Active' : 'Inactive'}</span></td>
                                        <td>{new Date(u.createdAt).toLocaleDateString()}</td>
                                        <td>
                                            <div className="flex gap-sm">
                                                <button className="btn btn-ghost btn-sm" onClick={() => toggleStatus(u)}>{u.isActive ? 'Deactivate' : 'Activate'}</button>
                                                <button className="btn btn-ghost btn-sm" onClick={() => toggleAdmin(u)}>{u.roles.includes('Admin') ? 'Remove Admin' : 'Make Admin'}</button>
                                            </div>
                                        </td>
                                    </tr>
                                ))}
                            </tbody>
                        </table>
                    </div>
                    <Pagination page={page} totalPages={totalPages} onPageChange={setPage} />
                </>
            )}
        </div>
    );
}
