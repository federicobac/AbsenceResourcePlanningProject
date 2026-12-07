
import {Link} from "react-router";
import {useAuth} from "@/AuthContext.tsx";
import {LogoutButton} from "@/components/LogoutButton.tsx";
import {useEffect, useState} from "react";
import type {HolidayBalanceOverviewDto} from "../Api.ts";
import {api} from "@/apiClient.ts";

function formatHours (hours?: number) {
    return `${(hours ?? 0).toFixed(2)} h`
}
function EmployeeDashdboard(){
    const [overview, setOverview] =
    useState<HolidayBalanceOverviewDto | null>(null);

    const [projectionDate, setProjectionDate] = useState("");
    const [isLoading, setIsLoading] = useState(true);
    const [error, setError] = useState("");

    useEffect(() => {
        let cancelled = false;
        setIsLoading(true);
        setError("");

        api.api.holidayAccountGetMyOverview(
            projectionDate ? {projectionDate} :undefined
        )
            .then(response => {
                if (!cancelled) {
                    setOverview(response.data);
                }
            })
            .catch(error => {
                if (!cancelled) {
                    console.error(error);
                    setError("Unable to load holiday balances");
                }
            })
            .finally(()=>{
                if (!cancelled) {
                    setIsLoading(false);
                }
            });
        return () => {
            cancelled = true;
        };
    }, [projectionDate]);
    return (
        <>
            <section className="panel">
                <div className="section-heading">
                    <div>
                        <h2>My holiday balance</h2>
                        <p>
                            Your current and projected holiday entitlement.
                        </p>
                    </div>

                    <Link to="/holidays" className="button">
                        Manage requests
                    </Link>
                </div>

                <label className="field" htmlFor="projection-date">
                    Project balance on

                    <input
                        id="projection-date"
                        type="date"
                        min={overview?.asOfDate}
                        value={projectionDate}
                        onChange={event =>
                            setProjectionDate(event.target.value)
                        }
                    />
                </label>
            </section>

            {isLoading && (
                <p className="loading-state">
                    Loading holiday balances...
                </p>
            )}

            {error && (
                <p role="alert" className="status status-rejected">
                    {error}
                </p>
            )}

            {!isLoading && !error && overview && (
                <>
                    <div className="card-grid">
                        {overview.balances?.map(balance => (
                            <article
                                key={balance.accountType}
                                className="card"
                            >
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
                                        <th scope="row">
                                            Available today
                                        </th>
                                        <td>
                                            {formatHours(
                                                balance.availableTodayHours
                                            )}
                                        </td>
                                    </tr>

                                    <tr>
                                        <th scope="row">
                                            Earned, not yet usable
                                        </th>
                                        <td>
                                            {formatHours(
                                                balance.earnedNotYetUsableHours
                                            )}
                                        </td>
                                    </tr>

                                    {overview.projectionDate !==
                                        overview.asOfDate && (
                                            <tr>
                                                <th scope="row">
                                                    Approved future holidays
                                                </th>
                                                <td>
                                                    {formatHours(
                                                        balance.approvedFutureHolidayHours
                                                    )}
                                                </td>
                                            </tr>
                                        )}

                                    <tr>
                                        <th scope="row">
                                            Projected balance
                                        </th>
                                        <td>
                                            <strong>
                                                {formatHours(
                                                    balance.projectedBalanceHours
                                                )}
                                            </strong>
                                        </td>
                                    </tr>
                                    </tbody>
                                </table>
                            </article>
                        ))}
                    </div>

                    <p className="muted">
                        Balance as of {overview.asOfDate}.
                        Projection date: {overview.projectionDate}.
                    </p>
                </>
            )}
        </>
    );
}

export function App() {
    const {user} = useAuth();
    if (user?.role === "Employee") {
        return <EmployeeDashdboard/>;
    }
    if (user?.role === "Accountant") {
        return (
            <section className="panel">
                <div className="section-heading">
                    <div>
                        <h2>Accountant overview</h2>
                        <p>
                            Review holiday requests, transfers,
                            cancellations and employee absences.
                        </p>
                    </div>
                </div>

                <Link to="/accountant" className="button">
                    Open accountant workspace
                </Link>
            </section>
        );
    }

    if (user?.role === "Admin"){
        return (
            <section className="panel">
                <div className="section-heading">
                    <div>
                        <h2>Administration overview</h2>
                        <p>
                            Manage employees, working schedules,
                            holiday rules and company holidays.
                        </p>
                    </div>
                </div>

                <Link to="/admin" className="button">
                    Open administration
                </Link>
            </section>
        );
    }

    return <p>Unsupported user role</p>;
}

export default App;
