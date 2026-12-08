import { useEffect, useState } from 'react';
import { Save } from 'lucide-react';
import toast from 'react-hot-toast';
import { settingsApi } from '../../api/settings';
import type { SiteSettingDto, UpdateSettingDto } from '../../types';

export default function AdminSettings() {
    const [settings, setSettings] = useState<SiteSettingDto[]>([]);
    const [loading, setLoading] = useState(true);
    const [saving, setSaving] = useState(false);
    const [edits, setEdits] = useState<Record<string, string>>({});

    useEffect(() => {
        settingsApi.getAll().then((res) => {
            setSettings(res.data ?? []);
        }).catch(() => { }).finally(() => setLoading(false));
    }, []);

    const handleChange = (key: string, value: string) => {
        setEdits({ ...edits, [key]: value });
    };

    const handleSave = async () => {
        setSaving(true);
        const updates: UpdateSettingDto[] = Object.entries(edits).map(([key, value]) => ({ key, value }));
        try {
            await settingsApi.updateBatch({ settings: updates });
            toast.success('Settings saved');
            setEdits({});
            const res = await settingsApi.getAll();
            setSettings(res.data ?? []);
        } catch { toast.error('Failed to save'); }
        finally { setSaving(false); }
    };

    if (loading) return <div className="loading-page"><div className="spinner" /></div>;

    const groups = settings.reduce<Record<string, SiteSettingDto[]>>((acc, s) => {
        const g = s.group || 'General';
        (acc[g] = acc[g] || []).push(s);
        return acc;
    }, {});

    return (
        <div className="fade-in">
            <div className="admin-header">
                <h1>Settings</h1>
                <button className="btn btn-primary" onClick={handleSave} disabled={saving || Object.keys(edits).length === 0}>
                    <Save size={16} /> {saving ? 'Saving...' : 'Save Changes'}
                </button>
            </div>

            {Object.entries(groups).map(([group, items]) => (
                <div key={group} className="card mb-lg">
                    <h3 style={{ fontWeight: 600, marginBottom: 16, textTransform: 'capitalize' }}>{group}</h3>
                    {items.map((s) => (
                        <div key={s.key} className="form-group mb-md">
                            <label className="form-label" htmlFor={`setting-${s.key}`}>{s.key.replace(/([A-Z])/g, ' $1').replace(/^./, (c) => c.toUpperCase())}</label>
                            <div style={{ display: 'flex', gap: 8, alignItems: 'center' }}>
                                {s.value && s.value.length > 100 ? (
                                    <textarea
                                        id={`setting-${s.key}`}
                                        className="form-input w-full" rows={3}
                                        value={edits[s.key] ?? s.value ?? ''}
                                        onChange={(e) => handleChange(s.key, e.target.value)}
                                    />
                                ) : (
                                    <input
                                        id={`setting-${s.key}`}
                                        className="form-input w-full"
                                        value={edits[s.key] ?? s.value ?? ''}
                                        onChange={(e) => handleChange(s.key, e.target.value)}
                                    />
                                )}
                            </div>
                            {s.description && <span style={{ fontSize: 'var(--font-xs)', color: 'var(--text-muted)' }}>{s.description}</span>}
                        </div>
                    ))}
                </div>
            ))}
        </div>
    );
}
