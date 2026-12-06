import { useEffect, useState, type FormEvent } from "react";
import toast from "react-hot-toast";
import type { HolidayDateDto } from "../../Api.ts";
import { api } from "@/apiClient.ts";

function currentYearDenmark() {
    return Number(new Intl.DateTimeFormat("en-GB", {
        timeZone: "Europe/Copenhagen",
        year: "numeric"
    }).format(new Date()));
}

export function AdminHolidays() {
    const [year, setYear] = useState(currentYearDenmark);
    const [yearInput, setYearInput] = useState(String(currentYearDenmark()));
    const [holidays, setHolidays] = useState<HolidayDateDto[]>([]);
    const [loading, setLoading] = useState(true);
    const [error, setError] = useState(false);
    const [reload, setReload] = useState(0);

    const [showForm, setShowForm] = useState(false);
    const [editingId, setEditingId] = useState<string | null>(null);
    const [date, setDate] = useState("");
    const [name, setName] = useState("");
    const [submitting, setSubmitting] = useState(false);

    useEffect(() => {
        let active = true;
        setLoading(true);
        setError(false);

        api.api.holidayDateGetHolidays(year)
            .then(response => {
                if (active) setHolidays(response.data);
            })
            .catch(error => {
                if (active) {
                    console.error(error);
                    setError(true);
                }
            })
            .finally(() => {
                if (active) setLoading(false);
            });

        return () => { active = false; };
    }, [year, reload]);

    function loadYear(event: FormEvent<HTMLFormElement>) {
        event.preventDefault();
        const requestedYear = Number(yearInput);
        if (!Number.isInteger(requestedYear) ||
            requestedYear < 1 ||
            requestedYear > currentYearDenmark() + 3) {
            toast.error("Select a year within the supported holiday horizon.");
            return;
        }
        if (requestedYear === year) setReload(value => value + 1);
        else setYear(requestedYear);
    }

    function closeForm() {
        setShowForm(false);
        setEditingId(null);
        setDate("");
        setName("");
    }

    function startCreate() {
        setEditingId(null);
        setDate("");
        setName("");
        setShowForm(true);
    }

    function startEdit(holiday: HolidayDateDto) {
        if (holiday.type !== "Company" || !holiday.holidayDateId) return;
        setEditingId(holiday.holidayDateId);
        setDate(holiday.date ?? "");
        setName(holiday.name ?? "");
        setShowForm(true);
    }

    async function handleSave(event: FormEvent<HTMLFormElement>) {
        event.preventDefault();
        if (!date || !name.trim() || submitting) return;

        setSubmitting(true);
        try {
            const dto = { date, name: name.trim() };
            if (editingId) {
                await api.api.holidayDateUpdateCompanyHoliday(editingId, dto);
            } else {
                await api.api.holidayDateCreateCompanyHoliday(dto);
            }

            toast.success(editingId ? "Company holiday updated." : "Company holiday created.");
            closeForm();
            const savedYear = Number(date.slice(0, 4));
            if (savedYear !== year && savedYear >= 1 &&
                savedYear <= currentYearDenmark() + 3) {
                setYear(savedYear);
                setYearInput(String(savedYear));
            } else {
                setReload(value => value + 1);
            }
        } catch (error) {
            console.error(error);
            toast.error("Unable to save company holiday. Check the date and existing entries.");
        } finally {
            setSubmitting(false);
        }
    }

    async function handleDelete(holiday: HolidayDateDto) {
        if (holiday.type !== "Company" || !holiday.holidayDateId || submitting) return;
        if (!window.confirm(`Delete the company holiday "${holiday.name}"?`)) return;

        setSubmitting(true);
        try {
            await api.api.holidayDateDeleteCompanyHoliday(holiday.holidayDateId);
            toast.success("Company holiday deleted.");
            closeForm();
            setReload(value => value + 1);
        } catch (error) {
            console.error(error);
            toast.error("Unable to delete company holiday.");
        } finally {
            setSubmitting(false);
        }
    }

    return (
        <section aria-label="Holidays">
            <div className="section-heading">
                <div>
                    <h2>Holidays</h2>
                    <p>Danish public holidays are imported automatically. Manage company holidays here.</p>
                </div>
                <button
                    type="button"
                    className="button"
                    onClick={startCreate}
                    disabled={showForm || submitting}
                >
                    Add company holiday
                </button>
            </div>

            <form onSubmit={loadYear} className="form-actions" style={{ alignItems: "end", marginBottom: 20 }}>
                <label className="field" htmlFor="holiday-year">
                    Calendar year
                    <input
                        id="holiday-year"
                        type="number"
                        min="1"
                        max={currentYearDenmark() + 3}
                        value={yearInput}
                        onChange={event => setYearInput(event.target.value)}
                        style={{ width: 110 }}
                    />
                </label>
                <button type="submit" className="button secondary" disabled={loading || submitting}>
                    Load year
                </button>
                <button
                    type="button"
                    className="button secondary"
                    onClick={() => setReload(value => value + 1)}
                    disabled={loading || submitting}
                >
                    Refresh
                </button>
            </form>

            {showForm && (
                <form className="card" onSubmit={event => void handleSave(event)} style={{ marginBottom: 20 }}>
                    <h3>{editingId ? "Edit company holiday" : "New company holiday"}</h3>
                    <div className="card-grid" style={{ marginTop: 16 }}>
                        <label className="field">
                            Date
                            <input
                                type="date"
                                required
                                value={date}
                                onChange={event => setDate(event.target.value)}
                            />
                        </label>
                        <label className="field">
                            Name
                            <input
                                required
                                value={name}
                                onChange={event => setName(event.target.value)}
                            />
                        </label>
                    </div>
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
                            {submitting ? "Saving..." : editingId ? "Save changes" : "Create holiday"}
                        </button>
                    </div>
                </form>
            )}

            {loading && <p className="loading-state">Loading holidays...</p>}

            {!loading && error && (
                <p role="alert" className="status status-rejected">
                    Unable to load holidays for {year}. Public holiday retrieval may be unavailable.
                </p>
            )}

            {!loading && !error && holidays.length === 0 && (
                <p className="empty-state">No holidays found for {year}.</p>
            )}

            {!loading && !error && holidays.length > 0 && (
                <div className="table-wrapper">
                    <table>
                        <thead>
                        <tr>
                            <th>Date</th>
                            <th>Name</th>
                            <th>Type</th>
                            <th>Actions</th>
                        </tr>
                        </thead>
                        <tbody>
                        {holidays.map(holiday => (
                            <tr key={holiday.holidayDateId}>
                                <td>{holiday.date}</td>
                                <td>{holiday.name}</td>
                                <td>{holiday.type === "Public" ? "Danish public" : "Company"}</td>
                                <td>
                                    {holiday.type === "Company" ? (
                                        <div className="form-actions" style={{ marginTop: 0 }}>
                                            <button
                                                type="button"
                                                className="button secondary"
                                                disabled={submitting || showForm}
                                                onClick={() => startEdit(holiday)}
                                            >
                                                Edit
                                            </button>
                                            <button
                                                type="button"
                                                className="button danger"
                                                disabled={submitting || showForm}
                                                onClick={() => void handleDelete(holiday)}
                                            >
                                                Delete
                                            </button>
                                        </div>
                                    ) : "Read-only"}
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
