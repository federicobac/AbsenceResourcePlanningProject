import { useEffect, useState, type FormEvent } from "react";
import toast from "react-hot-toast";
import type {
    CreateGlobalRuleSetRequestDto,
    GlobalRuleSetDto,
    UpdateGlobalRuleSetRequestDto
} from "../../Api.ts";
import { api } from "@/apiClient.ts";

type NumericKey = Exclude<
    keyof UpdateGlobalRuleSetRequestDto,
    "name" | "holidayTransfersAllowed"
>;

type NumericField = {
    key: NumericKey;
    label: string;
    min?: number;
    max?: number;
    step?: string;
};

// Grouping keeps the form compact without introducing another component.
const fieldGroups: { title: string; fields: NumericField[] }[] = [
    {
        title: "General and statutory holiday",
        fields: [
            { key: "fullTimeWeeklyHours", label: "Full-time weekly hours", min: 0.01, step: "0.01" },
            { key: "statutoryAnnualDays", label: "Annual statutory days", min: 0.01, step: "0.01" },
            { key: "statutoryEarningStartMonth", label: "Earning starts · month", min: 1, max: 12 },
            { key: "statutoryEarningStartDay", label: "Earning starts · day", min: 1, max: 31 },
            { key: "statutoryUsageEndMonth", label: "Usage deadline · month", min: 1, max: 12 },
            { key: "statutoryUsageEndDay", label: "Usage deadline · day", min: 1, max: 31 }
        ]
    },
    {
        title: "Main holiday and notice",
        fields: [
            { key: "mainHolidayDays", label: "Main holiday days", min: 1 },
            { key: "mainHolidayStartMonth", label: "Main holiday starts · month", min: 1, max: 12 },
            { key: "mainHolidayStartDay", label: "Main holiday starts · day", min: 1, max: 31 },
            { key: "mainHolidayEndMonth", label: "Main holiday ends · month", min: 1, max: 12 },
            { key: "mainHolidayEndDay", label: "Main holiday ends · day", min: 1, max: 31 },
            { key: "mainHolidayNoticeMonths", label: "Main holiday notice (months)", min: 0 },
            { key: "otherHolidayNoticeMonths", label: "Other holiday notice (months)", min: 0 }
        ]
    },
    {
        title: "Sixth week",
        fields: [
            { key: "sixthWeekAnnualHours", label: "Annual sixth-week hours", min: 0.01, step: "0.01" },
            { key: "sixthWeekEarningStartMonth", label: "Earning starts · month", min: 1, max: 12 },
            { key: "sixthWeekEarningStartDay", label: "Earning starts · day", min: 1, max: 31 },
            { key: "sixthWeekUsageStartMonth", label: "Usage starts · month", min: 1, max: 12 },
            { key: "sixthWeekUsageStartDay", label: "Usage starts · day", min: 1, max: 31 },
            { key: "sixthWeekUsageEndMonth", label: "Usage ends · month", min: 1, max: 12 },
            { key: "sixthWeekUsageEndDay", label: "Usage ends · day", min: 1, max: 31 }
        ]
    },
    {
        title: "Debt and transfers",
        fields: [
            { key: "maxStatutoryDebtDays", label: "Maximum advance days", min: 0 },
            { key: "fifthWeekTransferDeadlineMonth", label: "Fifth-week transfer deadline · month", min: 1, max: 12 },
            { key: "fifthWeekTransferDeadlineDay", label: "Fifth-week transfer deadline · day", min: 1, max: 31 },
            { key: "sixthWeekTransferDeadlineMonth", label: "Sixth-week transfer deadline · month", min: 1, max: 12 },
            { key: "sixthWeekTransferDeadlineDay", label: "Sixth-week transfer deadline · day", min: 1, max: 31 }
        ]
    }
];

function todayDenmark() {
    return new Intl.DateTimeFormat("sv-SE", {
        timeZone: "Europe/Copenhagen",
        year: "numeric",
        month: "2-digit",
        day: "2-digit"
    }).format(new Date());
}

function getStatus(rule: GlobalRuleSetDto) {
    const today = todayDenmark();
    if (rule.validFrom && rule.validFrom > today) return "Scheduled";
    if (rule.validUntil && rule.validUntil < today) return "Historical";
    return "Active";
}

// The response DTO has an ID and end date; neither belongs in POST/PUT bodies.
function ruleToForm(rule: GlobalRuleSetDto): CreateGlobalRuleSetRequestDto {
    const { globalRuleSetId: _id, validUntil: _until, ...values } = rule;
    return values;
}

export function AdminGlobalRules() {
    const [rules, setRules] = useState<GlobalRuleSetDto[]>([]);
    const [loading, setLoading] = useState(true);
    const [error, setError] = useState(false);

    const [mode, setMode] = useState<"create" | "edit" | null>(null);
    const [editingId, setEditingId] = useState<string | null>(null);
    const [form, setForm] = useState<CreateGlobalRuleSetRequestDto | null>(null);
    const [submitting, setSubmitting] = useState(false);

    const scheduled = rules.find(rule => getStatus(rule) === "Scheduled");

    async function loadRules() {
        setLoading(true);
        setError(false);

        try {
            const response = await api.api.globalRuleSetGetRuleSets();
            setRules(response.data);
        } catch (error) {
            console.error(error);
            setError(true);
        } finally {
            setLoading(false);
        }
    }

    useEffect(() => {
        void loadRules();
    }, []);

    function closeForm() {
        setMode(null);
        setEditingId(null);
        setForm(null);
    }

    function startCreate() {
        if (scheduled || rules.length === 0) return;

        // The API returns chronological history. Copy the most recent rules,
        // rather than duplicating business defaults in the frontend.
        const latest = rules[rules.length - 1];
        if (!latest) return;

        setForm({ ...ruleToForm(latest), validFrom: "" });
        setEditingId(null);
        setMode("create");
    }

    function startEdit(rule: GlobalRuleSetDto) {
        if (!rule.globalRuleSetId || getStatus(rule) !== "Scheduled") return;
        setForm(ruleToForm(rule));
        setEditingId(rule.globalRuleSetId);
        setMode("edit");
    }

    function setNumber(key: NumericKey, value: string) {
        setForm(current => current
            ? { ...current, [key]: value === "" ? undefined : Number(value) }
            : current);
    }

    async function handleSave(event: FormEvent<HTMLFormElement>) {
        event.preventDefault();
        if (!form || !mode || submitting) return;
        if (!form.name?.trim()) {
            toast.error("Enter a rule set name.");
            return;
        }
        if (fieldGroups.some(group => group.fields.some(field =>
            form[field.key] === undefined || !Number.isFinite(form[field.key])
        ))) {
            toast.error("Complete all rule settings.");
            return;
        }
        if (mode === "create" && (!form.validFrom || form.validFrom < todayDenmark())) {
            toast.error("Select today or a future effective date.");
            return;
        }
        if (mode === "edit" && !editingId) return;

        setSubmitting(true);
        try {
            if (mode === "create") {
                await api.api.globalRuleSetCreateRuleSet({
                    ...form,
                    name: form.name.trim()
                });
            } else if (editingId) {
                const { validFrom: _validFrom, ...values } = form;
                await api.api.globalRuleSetUpdateRuleSet(editingId, {
                    ...values,
                    name: form.name.trim()
                });
            }

            toast.success(mode === "create" ? "Rule set created." : "Scheduled rule set updated.");
            closeForm();
            await loadRules();
        } catch (error) {
            console.error(error);
            toast.error("Unable to save rule set. Check the settings and effective date.");
        } finally {
            setSubmitting(false);
        }
    }

    async function handleDelete(rule: GlobalRuleSetDto) {
        if (!rule.globalRuleSetId || getStatus(rule) !== "Scheduled" || submitting) return;
        if (!window.confirm(`Delete the scheduled rule set "${rule.name}"?`)) return;

        setSubmitting(true);
        try {
            await api.api.globalRuleSetDeleteRuleSet(rule.globalRuleSetId);
            toast.success("Scheduled rule set deleted.");
            closeForm();
            await loadRules();
        } catch (error) {
            console.error(error);
            toast.error("Unable to delete scheduled rule set.");
        } finally {
            setSubmitting(false);
        }
    }

    return (
        <section aria-label="Global rule sets">
            <div className="section-heading">
                <div>
                    <h2>Global rules</h2>
                    <p>Current, scheduled, and historical organization-wide settings.</p>
                    <small className="muted">Only future rule sets can be edited or deleted. One future change at a time.</small>
                </div>
                <div className="form-actions" style={{ marginTop: 0 }}>
                    <button
                        type="button"
                        className="button"
                        onClick={startCreate}
                        disabled={loading || error || !!scheduled || !!mode || rules.length === 0 || submitting}
                    >
                        Schedule new rules
                    </button>
                    <button
                        type="button"
                        className="button secondary"
                        onClick={() => void loadRules()}
                        disabled={loading || submitting}
                    >
                        Refresh
                    </button>
                </div>
            </div>

            {!loading && !error && rules.length === 0 && (
                <p className="empty-state">
                    No rule sets found. Check the backend's initial configuration seed before scheduling changes.
                </p>
            )}

            {mode && form && (
                <form className="card" onSubmit={event => void handleSave(event)} style={{ marginBottom: 20 }}>
                    <div className="section-heading">
                        <div>
                            <h3>{mode === "create" ? "Schedule new rule set" : "Edit scheduled rule set"}</h3>
                            <p>{mode === "create"
                                ? "Values are copied from the latest configuration. Set an effective date and review every field."
                                : `Effective from ${form.validFrom}. To change the effective date, delete and recreate the scheduled rule set.`}</p>
                        </div>
                    </div>

                    <div className="card-grid">
                        <label className="field">
                            Name
                            <input
                                required
                                value={form.name ?? ""}
                                onChange={event => setForm(current => current
                                    ? { ...current, name: event.target.value }
                                    : current)}
                            />
                        </label>
                        {mode === "create" && (
                            <label className="field">
                                Valid from
                                <input
                                    type="date"
                                    required
                                    min={todayDenmark()}
                                    value={form.validFrom ?? ""}
                                    onChange={event => setForm(current => current
                                        ? { ...current, validFrom: event.target.value }
                                        : current)}
                                />
                            </label>
                        )}
                    </div>

                    {fieldGroups.map(group => (
                        <div key={group.title} style={{ marginTop: 20 }}>
                            <h3 style={{ marginBottom: 12 }}>{group.title}</h3>
                            <div className="card-grid">
                                {group.fields.map(field => (
                                    <label className="field" key={field.key}>
                                        {field.label}
                                        <input
                                            type="number"
                                            required
                                            min={field.min ?? 0}
                                            max={field.max}
                                            step={field.step ?? "1"}
                                            value={form[field.key] ?? ""}
                                            onChange={event => setNumber(field.key, event.target.value)}
                                        />
                                    </label>
                                ))}
                            </div>
                        </div>
                    ))}

                    <label className="field" style={{ marginTop: 20 }}>
                        <span>Allow holiday transfers</span>
                        <input
                            type="checkbox"
                            style={{ width: "auto", minHeight: "auto", alignSelf: "flex-start" }}
                            checked={form.holidayTransfersAllowed ?? false}
                            onChange={event => setForm(current => current
                                ? { ...current, holidayTransfersAllowed: event.target.checked }
                                : current)}
                        />
                    </label>

                    <div className="form-actions">
                        <button
                            type="button"
                            className="button secondary"
                            onClick={closeForm}
                            disabled={submitting}
                        >
                            Cancel
                        </button>
                        <button type="submit" className="button" disabled={submitting}>
                            {submitting ? "Saving..." : mode === "create" ? "Schedule rule set" : "Save changes"}
                        </button>
                    </div>
                </form>
            )}

            {loading && <p className="loading-state">Loading global rules...</p>}
            {!loading && error && (
                <p role="alert" className="status status-rejected">Unable to load global rules.</p>
            )}
            {!loading && !error && rules.length > 0 && (
                <div className="table-wrapper">
                    <table>
                        <thead>
                        <tr>
                            <th>Name</th>
                            <th>Valid from</th>
                            <th>Valid until</th>
                            <th>Status</th>
                            <th>Weekly hours</th>
                            <th>Statutory days</th>
                            <th>Week 6 hours</th>
                            <th>Debt limit (days)</th>
                            <th>Transfers</th>
                            <th>Actions</th>
                        </tr>
                        </thead>
                        <tbody>
                        {rules.map(rule => (
                            <tr key={rule.globalRuleSetId}>
                                <td>{rule.name}</td>
                                <td>{rule.validFrom}</td>
                                <td>{rule.validUntil ?? "Open-ended"}</td>
                                <td>{getStatus(rule)}</td>
                                <td>{rule.fullTimeWeeklyHours}</td>
                                <td>{rule.statutoryAnnualDays}</td>
                                <td>{rule.sixthWeekAnnualHours}</td>
                                <td>{rule.maxStatutoryDebtDays}</td>
                                <td>{rule.holidayTransfersAllowed ? "Allowed" : "Not allowed"}</td>
                                <td>
                                    {getStatus(rule) === "Scheduled" && (
                                        <div className="form-actions" style={{ marginTop: 0 }}>
                                            <button
                                                type="button"
                                                className="button secondary"
                                                onClick={() => startEdit(rule)}
                                                disabled={submitting}
                                            >
                                                Edit
                                            </button>
                                            <button
                                                type="button"
                                                className="button danger"
                                                onClick={() => void handleDelete(rule)}
                                                disabled={submitting}
                                            >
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
