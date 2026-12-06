import { useEffect, useState } from "react";
import type { HolidayBalanceOverviewDto, UserDto } from "../../Api.ts";
import { api } from "@/apiClient.ts";
import {AccountantEmployeeAbsences} from "@/components/AccountantEmployeeAbsences.tsx";

function formatHours(hours?: number) {
    return `${(hours ?? 0).toFixed(2)} h`;
}

export function AccountantEmployees() {
    const [employees, setEmployees] = useState<UserDto[]>([]);
    const [loading, setLoading] = useState(true);
    const [error, setError] = useState(false);

    const [selectedEmployeeId, setSelectedEmployeeId] = useState<string | null>(null);
    const [projectionDate, setProjectionDate] = useState("");
    const [overview, setOverview] = useState<HolidayBalanceOverviewDto | null>(null);
    const [loadingOverview, setLoadingOverview] = useState(false);
    const [overviewError, setOverviewError] = useState(false);
    const [overviewReload, setOverviewReload] = useState(0);

    const selectedEmployee = employees.find(e => e.userId === selectedEmployeeId);

    const today = new Intl.DateTimeFormat("sv-SE", {
        timeZone: "Europe/Copenhagen",
        year: "numeric",
        month: "2-digit",
        day: "2-digit"
    }).format(new Date());

    const maxYear = Number(today.slice(0, 4)) + 3;
    const month = Number(today.slice(5, 7));
    const maxDay = Math.min(
        Number(today.slice(8, 10)),
        new Date(Date.UTC(maxYear, month, 0)).getUTCDate()
    );
    const maxDate = `${maxYear}-${today.slice(5, 7)}-${String(maxDay).padStart(2, "0")}`;

    async function loadEmployees() {
        setLoading(true);
        setError(false);

        try {
            const response = await api.api.userGetEmployees();
            setEmployees(response.data);
        } catch (error) {
            console.error(error);
            setError(true);
        } finally {
            setLoading(false);
        }
    }

    useEffect(() => {
        void loadEmployees();
    }, []);

    useEffect(() => {
        if (!selectedEmployeeId) {
            setOverview(null);
            return;
        }

        let cancelled = false;
        setOverview(null);
        setOverviewError(false);
        setLoadingOverview(true);

        api.api.holidayAccountGetEmployeeOverview(
            selectedEmployeeId,
            projectionDate ? { projectionDate } : undefined
        )
            .then(response => {
                if (!cancelled) setOverview(response.data);
            })
            .catch(error => {
                if (!cancelled) {
                    console.error(error);
                    setOverviewError(true);
                }
            })
            .finally(() => {
                if (!cancelled) setLoadingOverview(false);
            });

        return () => {
            cancelled = true;
        };
    }, [selectedEmployeeId, projectionDate,overviewReload]);

    function selectEmployee(userId: string) {
        setSelectedEmployeeId(userId);
        setProjectionDate("");
        setOverview(null);
    }

    return (
        <section aria-label="Employees">
            <div className="section-heading">
                <div>
                    <h2>Employees</h2>
                    <p>Select an employee to view their holiday balances.</p>
                </div>

                <button
                    type="button"
                    className="button secondary"
                    onClick={() => void loadEmployees()}
                    disabled={loading}
                >
                    Refresh
                </button>
            </div>

            {loading && <p className="loading-state">Loading employees...</p>}

            {!loading && error && (
                <p role="alert" className="status status-rejected">
                    Unable to load employees.
                </p>
            )}

            {!loading && !error && employees.length === 0 && (
                <p className="empty-state">No employees found.</p>
            )}

            {!loading && !error && employees.length > 0 && (
                <div className="table-wrapper">
                    <table>
                        <thead>
                        <tr>
                            <th>Username</th>
                            <th>Email</th>
                            <th>Action</th>
                        </tr>
                        </thead>
                        <tbody>
                        {employees.map(employee => (
                            <tr key={employee.userId}>
                                <td>{employee.username}</td>
                                <td>{employee.email}</td>
                                <td>
                                    <button
                                        type="button"
                                        className="button secondary"
                                        disabled={!employee.userId}
                                        aria-pressed={selectedEmployeeId === employee.userId}
                                        onClick={() => {
                                            if (employee.userId) selectEmployee(employee.userId);
                                        }}
                                    >
                                        {selectedEmployeeId === employee.userId
                                            ? "Selected"
                                            : "View balance"}
                                    </button>
                                </td>
                            </tr>
                        ))}
                        </tbody>
                    </table>
                </div>
            )}

            {selectedEmployee && !error && (
                <div style={{ marginTop: 24 }}>
                    <hr />

                    <div className="section-heading">
                        <div>
                            <h2>{selectedEmployee.username} — Holiday balance</h2>
                            <p>Current entitlement and projected balances.</p>
                        </div>
                    </div>

                    <label className="field" htmlFor="employee-projection-date">
                        Project balance on
                        <input
                            id="employee-projection-date"
                            type="date"
                            min={today}
                            max={maxDate}
                            value={projectionDate}
                            onChange={event => {
                                setOverview(null);
                                setProjectionDate(event.target.value);
                            }}
                        />
                    </label>

                    {loadingOverview && (
                        <p className="loading-state">Loading holiday balances...</p>
                    )}

                    {!loadingOverview && overviewError && (
                        <p role="alert" className="status status-rejected">
                            Unable to load this employee's holiday balances.
                        </p>
                    )}

                    {!loadingOverview && !overviewError && overview && (
                        <>
                            <div className="card-grid" style={{ marginTop: 20 }}>
                                {overview.balances?.map(balance => (
                                    <article className="card" key={balance.accountType}>
                                        <div className="section-heading">
                                            <div>
                                                <p className="eyebrow">
                                                    {balance.accountType === "STATUTORY"
                                                        ? "Statutory holiday"
                                                        : "Additional entitlement"}
                                                </p>
                                                <h2>
                                                    {balance.accountType === "STATUTORY"
                                                        ? "Weeks 1–5"
                                                        : "Week 6"}
                                                </h2>
                                            </div>
                                        </div>

                                        <table>
                                            <tbody>
                                            <tr>
                                                <th scope="row">Available today</th>
                                                <td>{formatHours(balance.availableTodayHours)}</td>
                                            </tr>
                                            <tr>
                                                <th scope="row">Earned, not yet usable</th>
                                                <td>{formatHours(balance.earnedNotYetUsableHours)}</td>
                                            </tr>
                                            {overview.projectionDate !== overview.asOfDate && (
                                                <tr>
                                                    <th scope="row">Approved future holidays</th>
                                                    <td>{formatHours(balance.approvedFutureHolidayHours)}</td>
                                                </tr>
                                            )}
                                            <tr>
                                                <th scope="row">Projected balance</th>
                                                <td>
                                                    <strong>
                                                        {formatHours(balance.projectedBalanceHours)}
                                                    </strong>
                                                </td>
                                            </tr>
                                            </tbody>
                                        </table>
                                    </article>
                                ))}
                            </div>

                            <p className="muted" style={{ marginTop: 16 }}>
                                Balance as of {overview.asOfDate}.
                                Projection date: {overview.projectionDate}.
                            </p>
                        </>
                    )}
                </div>
            )}
            {selectedEmployee && selectedEmployeeId && !error && (
                <AccountantEmployeeAbsences
                    employeeId={selectedEmployeeId}
                    onAbsenceRecorded={() =>
                        setOverviewReload(value => value + 1)
                    }
                />
            )}</section>
    );
}
