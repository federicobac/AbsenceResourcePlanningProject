import { useEffect, useState, type FormEvent } from "react";
import toast from "react-hot-toast";
import type { CreateWorkingScheduleRequestDto, WorkingScheduleDto } from "../../Api.ts";
import { api } from "@/apiClient.ts";

const weekdays = [
    { key: "monday", label: "Monday" },
    { key: "tuesday", label: "Tuesday" },
    { key: "wednesday", label: "Wednesday" },
    { key: "thursday", label: "Thursday" },
    { key: "friday", label: "Friday" }
] as const;

type Weekday = typeof weekdays[number]["key"];
type DayHours = { from: string; to: string };

const emptyHours: Record<Weekday, DayHours> = {
    monday: { from: "", to: "" },
    tuesday: { from: "", to: "" },
    wednesday: { from: "", to: "" },
    thursday: { from: "", to: "" },
    friday: { from: "", to: "" }
};

function apiTime(time: string) {
    return time ? `${time}:00` : null;
}

function displayDay(from?: string | null, to?: string | null) {
    return from && to ? `${from.slice(0, 5)}–${to.slice(0, 5)}` : "Off";
}

export function AdminWorkingSchedules({ employeeId }: { employeeId: string }) {
    const [schedules, setSchedules] = useState<WorkingScheduleDto[]>([]);
    const [loading, setLoading] = useState(true);
    const [error, setError] = useState(false);
    const [reload, setReload] = useState(0);

    const [showForm, setShowForm] = useState(false);
    const [validFrom, setValidFrom] = useState("");
    const [employmentType, setEmploymentType] = useState("FullTime");
    const [hours, setHours] = useState(emptyHours);
    const [submitting, setSubmitting] = useState(false);

    useEffect(() => {
        let active = true;
        setLoading(true);
        setError(false);

        api.api.workingScheduleGetSchedules(employeeId)
            .then(response => {
                if (active) setSchedules(response.data);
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
    }, [employeeId, reload]);

    function updateTime(day: Weekday, field: "from" | "to", value: string) {
        setHours(current => ({
            ...current,
            [day]: { ...current[day], [field]: value }
        }));
    }

    function closeForm() {
        setShowForm(false);
        setValidFrom("");
        setEmploymentType("FullTime");
        setHours(emptyHours);
    }

    async function handleCreate(event: FormEvent<HTMLFormElement>) {
        event.preventDefault();

        if (weekdays.some(({ key }) => {
            const { from, to } = hours[key];
            return Boolean(from) !== Boolean(to) || (Boolean(from) && to <= from);
        })) {
            toast.error("Each working day needs a start and end time, with the end later.");
            return;
        }

        if (!weekdays.some(({ key }) => hours[key].from)) {
            toast.error("Enter working hours for at least one weekday.");
            return;
        }

        const dto: CreateWorkingScheduleRequestDto = {
            validFrom,
            validUntil: null,
            employmentType,
            mondayFrom: apiTime(hours.monday.from),
            mondayTo: apiTime(hours.monday.to),
            tuesdayFrom: apiTime(hours.tuesday.from),
            tuesdayTo: apiTime(hours.tuesday.to),
            wednesdayFrom: apiTime(hours.wednesday.from),
            wednesdayTo: apiTime(hours.wednesday.to),
            thursdayFrom: apiTime(hours.thursday.from),
            thursdayTo: apiTime(hours.thursday.to),
            fridayFrom: apiTime(hours.friday.from),
            fridayTo: apiTime(hours.friday.to)
        };

        setSubmitting(true);
        try {
            await api.api.workingScheduleCreateSchedule(employeeId, dto);
            toast.success("Working schedule created.");
            closeForm();
            setReload(value => value + 1);
        } catch (error) {
            console.error(error);
            toast.error("Unable to create schedule. Check dates and working hours.");
        } finally {
            setSubmitting(false);
        }
    }

    return (
        <section aria-label="Working schedules" style={{ marginTop: 24 }}>
            <div className="section-heading">
                <div>
                    <h2>Working schedules</h2>
                    <p>View schedule history and register a new effective schedule.</p>
                </div>
                <div className="form-actions" style={{ marginTop: 0 }}>
                    <button type="button" className="button"
                            disabled={showForm || submitting}
                            onClick={() => setShowForm(true)}>
                        New schedule
                    </button>
                    <button type="button" className="button secondary"
                            disabled={loading || submitting}
                            onClick={() => setReload(value => value + 1)}>
                        Refresh
                    </button>
                </div>
            </div>

            {showForm && (
                <form className="card" onSubmit={event => void handleCreate(event)}
                      style={{ marginBottom: 20 }}>
                    <div className="card-grid">
                        <label className="field">
                            Valid from
                            <input type="date" required value={validFrom}
                                   onChange={event => setValidFrom(event.target.value)} />
                        </label>
                        <label className="field">
                            Employment type
                            <select value={employmentType}
                                    onChange={event => setEmploymentType(event.target.value)}>
                                <option value="FullTime">Full-time</option>
                                <option value="PartTime">Part-time</option>
                            </select>
                        </label>
                    </div>

                    <p className="muted" style={{ marginBottom: 12 }}>
                        Leave both times empty for a non-working day. The previous open-ended
                        schedule will end the day before this one begins.
                    </p>
                    <div className="table-wrapper">
                        <table>
                            <thead><tr><th>Day</th><th>From</th><th>To</th></tr></thead>
                            <tbody>
                            {weekdays.map(({ key, label }) => (
                                <tr key={key}>
                                    <th scope="row">{label}</th>
                                    <td>
                                        <input type="time" aria-label={`${label} start time`}
                                               value={hours[key].from}
                                               onChange={event => updateTime(key, "from", event.target.value)} />
                                    </td>
                                    <td>
                                        <input type="time" aria-label={`${label} end time`}
                                               value={hours[key].to}
                                               onChange={event => updateTime(key, "to", event.target.value)} />
                                    </td>
                                </tr>
                            ))}
                            </tbody>
                        </table>
                    </div>
                    <div className="form-actions">
                        <button type="button" className="button secondary"
                                disabled={submitting} onClick={closeForm}>
                            Cancel
                        </button>
                        <button type="submit" className="button" disabled={submitting}>
                            {submitting ? "Creating..." : "Create schedule"}
                        </button>
                    </div>
                </form>
            )}

            {loading && <p className="loading-state">Loading schedules...</p>}
            {!loading && error && (
                <p role="alert" className="status status-rejected">
                    Unable to load working schedules.
                </p>
            )}
            {!loading && !error && schedules.length === 0 && (
                <p className="empty-state">No working schedules found.</p>
            )}
            {!loading && !error && schedules.length > 0 && (
                <div className="table-wrapper">
                    <table>
                        <thead>
                        <tr>
                            <th>Valid from</th><th>Valid until</th><th>Type</th>
                            <th>Mon</th><th>Tue</th><th>Wed</th><th>Thu</th><th>Fri</th>
                        </tr>
                        </thead>
                        <tbody>
                        {schedules.map(schedule => (
                            <tr key={schedule.workingScheduleId}>
                                <td>{schedule.validFrom}</td>
                                <td>{schedule.validUntil ?? "Open-ended"}</td>
                                <td>{schedule.employmentType}</td>
                                <td>{displayDay(schedule.mondayFrom, schedule.mondayTo)}</td>
                                <td>{displayDay(schedule.tuesdayFrom, schedule.tuesdayTo)}</td>
                                <td>{displayDay(schedule.wednesdayFrom, schedule.wednesdayTo)}</td>
                                <td>{displayDay(schedule.thursdayFrom, schedule.thursdayTo)}</td>
                                <td>{displayDay(schedule.fridayFrom, schedule.fridayTo)}</td>
                            </tr>
                        ))}
                        </tbody>
                    </table>
                </div>
            )}
        </section>
    );
}
