import { useEffect, useState } from "react";
import type { GlobalRuleSetDto } from "../../Api.ts";
import { api } from "@/apiClient.ts";

const today = new Intl.DateTimeFormat("sv-SE", {
    timeZone: "Europe/Copenhagen",
    year: "numeric",
    month: "2-digit",
    day: "2-digit"
}).format(new Date());

function getStatus(rule: GlobalRuleSetDto) {
    if (rule.validFrom && rule.validFrom > today) return "Scheduled";
    if (rule.validUntil && rule.validUntil < today) return "Historical";
    return "Active";
}

export function AdminGlobalRules() {
    const [rules, setRules] = useState<GlobalRuleSetDto[]>([]);
    const [loading, setLoading] = useState(true);
    const [error, setError] = useState(false);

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

    return (
        <section aria-label="Global rule sets">
            <div className="section-heading">
                <div>
                    <h2>Global rules</h2>
                    <p>Current, scheduled, and historical organization-wide settings.</p>
                </div>
                <button
                    type="button"
                    className="button secondary"
                    onClick={() => void loadRules()}
                    disabled={loading}
                >
                    Refresh
                </button>
            </div>

            {loading && <p className="loading-state">Loading global rules...</p>}
            {!loading && error && (
                <p role="alert" className="status status-rejected">
                    Unable to load global rules.
                </p>
            )}
            {!loading && !error && rules.length === 0 && (
                <p className="empty-state">No global rule sets found.</p>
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
                            </tr>
                        ))}
                        </tbody>
                    </table>
                </div>
            )}
        </section>
    );
}