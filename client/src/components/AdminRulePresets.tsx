import { useEffect, useState, type FormEvent } from "react";
import toast from "react-hot-toast";
import type { RulePresetDto, RulePresetPeriodDto } from "../../Api.ts";
import { api } from "@/apiClient.ts";

function todayDenmark() {
    return new Intl.DateTimeFormat("sv-SE", {
        timeZone: "Europe/Copenhagen",
        year: "numeric",
        month: "2-digit",
        day: "2-digit"
    }).format(new Date());
}

function getStatus(period: RulePresetPeriodDto) {
    const today = todayDenmark();
    if (period.validFrom && period.validFrom > today) return "Scheduled";
    if (period.validUntil && period.validUntil < today) return "Historical";
    return "Active";
}

export function AdminRulePresets() {
    const [presets, setPresets] = useState<RulePresetDto[]>([]);
    const [periods, setPeriods] = useState<RulePresetPeriodDto[]>([]);
    const [loading, setLoading] = useState(true);
    const [error, setError] = useState(false);

    const [mode, setMode] = useState<"create" | "edit" | null>(null);
    const [editingId, setEditingId] = useState<string | null>(null);
    const [presetCode, setPresetCode] = useState("");
    const [validFrom, setValidFrom] = useState("");
    const [submitting, setSubmitting] = useState(false);

    const scheduled = periods.find(period => getStatus(period) === "Scheduled");

    async function loadPresets() {
        setLoading(true);
        setError(false);

        try {
            const [presetResponse, periodResponse] = await Promise.all([
                api.api.rulePresetGetPresets(),
                api.api.rulePresetGetPresetPeriods()
            ]);
            setPresets(presetResponse.data);
            setPeriods(periodResponse.data);
        } catch (error) {
            console.error(error);
            setError(true);
        } finally {
            setLoading(false);
        }
    }

    useEffect(() => {
        void loadPresets();
    }, []);

    function closeForm() {
        setMode(null);
        setEditingId(null);
        setPresetCode("");
        setValidFrom("");
    }

    function startCreate() {
        if (scheduled || presets.length === 0) return;

        setPresetCode(periods.at(-1)?.rulePresetCode ?? presets[0]?.rulePresetCode ?? "");
        setValidFrom("");
        setEditingId(null);
        setMode("create");
    }

    function startEdit(period: RulePresetPeriodDto) {
        if (!period.rulePresetPeriodId || getStatus(period) !== "Scheduled") return;

        setEditingId(period.rulePresetPeriodId);
        setPresetCode(period.rulePresetCode ?? "");
        setValidFrom(period.validFrom ?? "");
        setMode("edit");
    }

    async function handleSave(event: FormEvent<HTMLFormElement>) {
        event.preventDefault();

        if (!mode || submitting || !presetCode || !validFrom) return;

        if (validFrom < todayDenmark()) {
            toast.error("Select today or a future effective date.");
            return;
        }

        if (mode === "edit" && !editingId) return;

        setSubmitting(true);

        try {
            const dto = { rulePresetCode: presetCode, validFrom };

            if (mode === "create") {
                await api.api.rulePresetCreatePresetPeriod(dto);
            } else if (editingId) {
                await api.api.rulePresetUpdatePresetPeriod(editingId, dto);
            }

            toast.success(mode === "create"
                ? "Preset change scheduled."
                : "Scheduled preset updated.");
            closeForm();
            await loadPresets();
        } catch (error) {
            console.error(error);
            toast.error("Unable to save the preset selection.");
        } finally {
            setSubmitting(false);
        }
    }

    async function handleDelete(period: RulePresetPeriodDto) {
        if (!period.rulePresetPeriodId || getStatus(period) !== "Scheduled" || submitting) return;

        if (!window.confirm("Delete this scheduled preset change?")) return;

        setSubmitting(true);
        try {
            await api.api.rulePresetDeletePresetPeriod(period.rulePresetPeriodId);
            toast.success("Scheduled preset change deleted.");
            closeForm();
            await loadPresets();
        } catch (error) {
            console.error(error);
            toast.error("Unable to delete the scheduled preset change.");
        } finally {
            setSubmitting(false);
        }
    }

    function presetName(code?: string) {
        return presets.find(preset => preset.rulePresetCode === code)?.name ?? code ?? "—";
    }

    return (
        <section aria-label="Rule presets">
            <div className="section-heading">
                <div>
                    <h2>Rule presets</h2>
                    <p>Select the organization-wide holiday preset and view its history.</p>
                </div>
                <div className="form-actions" style={{ marginTop: 0 }}>
                    <button
                        type="button"
                        className="button"
                        onClick={startCreate}
                        disabled={loading || error || !!scheduled || !!mode || presets.length === 0 || submitting}
                    >
                        Schedule preset change
                    </button>
                    <button
                        type="button"
                        className="button secondary"
                        onClick={() => void loadPresets()}
                        disabled={loading || submitting}
                    >
                        Refresh
                    </button>
                </div>
            </div>

            {!loading && !error && (
                <p className="muted">
                    Available presets: {presets.length > 0
                    ? presets.map(preset => preset.name).join(" · ")
                    : "None configured"}
                </p>
            )}

            {mode && (
                <form className="card" onSubmit={event => void handleSave(event)} style={{ marginTop: 20, marginBottom: 20 }}>
                    <h3>{mode === "create" ? "Schedule preset change" : "Edit scheduled preset"}</h3>
                    <div className="card-grid">
                        <label className="field">
                            Rule preset
                            <select
                                required
                                value={presetCode}
                                onChange={event => setPresetCode(event.target.value)}
                            >
                                {presets.map(preset => (
                                    <option key={preset.rulePresetCode} value={preset.rulePresetCode}>
                                        {preset.name}
                                    </option>
                                ))}
                            </select>
                        </label>
                        <label className="field">
                            Valid from
                            <input
                                type="date"
                                required
                                min={todayDenmark()}
                                value={validFrom}
                                onChange={event => setValidFrom(event.target.value)}
                            />
                        </label>
                    </div>
                    <p className="muted">A new selection automatically ends the previous preset period. Only future selections can be changed or deleted.</p>
                    <div className="form-actions">
                        <button type="button" className="button secondary" onClick={closeForm} disabled={submitting}>
                            Cancel
                        </button>
                        <button type="submit" className="button" disabled={submitting || !presetCode || !validFrom}>
                            {submitting ? "Saving..." : mode === "create" ? "Schedule change" : "Save changes"}
                        </button>
                    </div>
                </form>
            )}

            {loading && <p className="loading-state">Loading preset periods...</p>}
            {!loading && error && <p role="alert" className="status status-rejected">Unable to load preset settings.</p>}
            {!loading && !error && periods.length === 0 && (
                <p className="empty-state">No preset periods found.</p>
            )}
            {!loading && !error && periods.length > 0 && (
                <div className="table-wrapper" style={{ marginTop: 16 }}>
                    <table>
                        <thead>
                        <tr>
                            <th>Preset</th>
                            <th>Valid from</th>
                            <th>Valid until</th>
                            <th>Status</th>
                            <th>Actions</th>
                        </tr>
                        </thead>
                        <tbody>
                        {periods.map(period => (
                            <tr key={period.rulePresetPeriodId}>
                                <td>{presetName(period.rulePresetCode)}</td>
                                <td>{period.validFrom}</td>
                                <td>{period.validUntil ?? "Open-ended"}</td>
                                <td>{getStatus(period)}</td>
                                <td>
                                    {getStatus(period) === "Scheduled" && (
                                        <div className="form-actions" style={{ marginTop: 0 }}>
                                            <button type="button" className="button secondary" disabled={submitting || !!mode} onClick={() => startEdit(period)}>
                                                Edit
                                            </button>
                                            <button type="button" className="button danger" disabled={submitting || !!mode} onClick={() => void handleDelete(period)}>
                                                Delete
                                            </button>
                                        </div>
                                    )}
                                </td>
                            </tr>
                        ))}
                        </tbody>
                    </table>
                </div>
            )}
        </section>
    );
}
