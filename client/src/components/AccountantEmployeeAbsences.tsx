import {type FormEvent, useEffect, useState} from "react";
import type { EmployeeAbsenceDto } from "../../Api.ts";
import { api } from "@/apiClient.ts";
import toast from "react-hot-toast";

type Props = {
    employeeId: string;
    onAbsenceRecorded: () => void;
};

export function AccountantEmployeeAbsences({ employeeId,onAbsenceRecorded }: Props) {
    const [absences, setAbsences] = useState<EmployeeAbsenceDto[]>([]);
    const [loading, setLoading] = useState(true);
    const [error, setError] = useState(false);

    const [absenceType, setAbsenceType] = useState("SICK_PAID");
    const [startDate, setStartDate] = useState("");
    const [endDate, setEndDate] = useState("");
    const [absentHours, setAbsentHours] = useState("");
    const [comment, setComment] = useState("");

    const [submitting, setSubmitting] = useState(false);

    const [reload, setReload] = useState(0);


    useEffect(() => {
        let active = true;

        setLoading(true);
        setError(false);

        api.api.employeeAbsenceGetEmployeeAbsences(employeeId)
            .then(response => {
                if (active) {
                    setAbsences(response.data);
                }
            })
            .catch(error => {
                if (active) {
                    console.error(error);
                    setError(true);
                }
            })
            .finally(() => {
                if (active) {
                    setLoading(false);
                }
            });

        return () => {
            active = false;
        };
    }, [employeeId,reload]);

    async function handleRecordAbsence(event: FormEvent<HTMLFormElement>) {
        event.preventDefault();

        if (!startDate || !endDate || endDate < startDate) {
            toast.error("Please select a valid date range.");
            return;
        }

        const hours = absentHours === "" ? null : Number(absentHours);

        if (hours !== null &&
            (!Number.isFinite(hours) || hours <= 0 || startDate !== endDate)) {
            toast.error("Partial hours must be positive and cover one day only.");
            return;
        }

        setSubmitting(true);

        try {
            await api.api.employeeAbsenceRecordAbsence(employeeId, {
                absenceType,
                startDate,
                endDate,
                absentHours: hours,
                comment: comment.trim() || null
            });

            toast.success("Employee absence recorded successfully.");

            setStartDate("");
            setEndDate("");
            setAbsentHours("");
            setComment("");

            setReload(value => value + 1);
            onAbsenceRecorded();

        } catch (error) {
            console.error(error);
            toast.error("Unable to record absence. Check dates, hours and overlaps.");

        } finally {
            setSubmitting(false);
        }
    }

    return (
        <section aria-label="Employee absences">
            <div className="section-heading">
                <div>
                    <h2>Register absence</h2>
                    <p>Record an employee absence.</p>
                </div>
            </div>

            <form onSubmit={event => void handleRecordAbsence(event)}>

                <div className="card-grid">

                    <label className="field">
                        Absence type

                        <select
                            value={absenceType}
                            onChange={event => setAbsenceType(event.target.value)}
                        >
                            <option value="SICK_PAID">Paid sick leave</option>
                            <option value="UNPAID_LEAVE">Unpaid leave</option>
                            <option value="NO_SHOW">No-show</option>
                        </select>
                    </label>

                    <label className="field">
                        Absent hours (optional)

                        <input
                            type="number"
                            min="0.01"
                            step="0.01"
                            placeholder="Blank = full day(s)"
                            value={absentHours}
                            disabled={startDate !== endDate}
                            onChange={event => setAbsentHours(event.target.value)}
                        />
                    </label>

                    <label className="field">
                        Start date

                        <input
                            type="date"
                            required
                            value={startDate}
                            onChange={event => {
                                setStartDate(event.target.value);

                                if (event.target.value !== endDate) {
                                    setAbsentHours("");
                                }
                            }}
                        />
                    </label>

                    <label className="field">
                        End date

                        <input
                            type="date"
                            min={startDate || undefined}
                            required
                            value={endDate}
                            onChange={event => {
                                setEndDate(event.target.value);

                                if (event.target.value !== startDate) {
                                    setAbsentHours("");
                                }
                            }}
                        />
                    </label>

                </div>

                <label className="field">
                    Comment (optional)

                    <textarea
                        value={comment}
                        onChange={event => setComment(event.target.value)}
                    />
                </label>

                <p className="muted">
                    Paid sick leave preserves holiday accrual.
                    Unpaid leave and no-show reduce accrual.
                    Leave hours empty for full-day absences.
                </p>

                <div className="form-actions">
                    <button
                        type="submit"
                        className="button"
                        disabled={submitting}
                    >
                        {submitting ? "Recording..." : "Record absence"}
                    </button>
                </div>

            </form>
            <div className="section-heading">
                <div>
                    <h2>Absence history</h2>
                    <p>Previously registered employee absences.</p>
                </div>
            </div>

            {loading && (
                <p className="loading-state">Loading absences...</p>
            )}

            {!loading && error && (
                <p role="alert" className="status status-rejected">
                    Unable to load employee absences.
                </p>
            )}

            {!loading && !error && absences.length === 0 && (
                <p className="empty-state">No absences recorded.</p>
            )}

            {!loading && !error && absences.length > 0 && (
                <div className="table-wrapper">
                    <table>
                        <thead>
                        <tr>
                            <th>Type</th>
                            <th>Start</th>
                            <th>End</th>
                            <th>Hours</th>
                            <th>Accrual eligible</th>
                            <th>Comment</th>
                        </tr>
                        </thead>
                        <tbody>
                        {absences.map(absence => (
                            <tr key={absence.employeeAbsenceId}>
                                <td>{absence.absenceType}</td>
                                <td>{absence.startDate}</td>
                                <td>{absence.endDate}</td>
                                <td>
                                    {absence.absentHours == null
                                        ? "Full day(s)"
                                        : `${absence.absentHours.toFixed(2)} h`}
                                </td>
                                <td>
                                    {absence.accrualEligible ? "Yes" : "No"}
                                </td>
                                <td>{absence.comment || "—"}</td>
                            </tr>
                        ))}
                        </tbody>
                    </table>
                </div>
            )}
        </section>
    );
}
