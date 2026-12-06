import { useEffect, useState } from "react";
import type { EmployeeAbsenceDto } from "../../Api.ts";
import { api } from "@/apiClient.ts";

type Props = {
    employeeId: string;
};

export function AccountantEmployeeAbsences({ employeeId }: Props) {
    const [absences, setAbsences] = useState<EmployeeAbsenceDto[]>([]);
    const [loading, setLoading] = useState(true);
    const [error, setError] = useState(false);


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
    }, [employeeId]);

    return (
        <section aria-label="Employee absences">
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
