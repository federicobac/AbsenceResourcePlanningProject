import {useEffect, useState} from "react";

import type {
    HolidayRequestDto,
    HolidayCancellationRequestDto,
    HolidayTransferRequestDto
} from "../../Api.ts";

import {api} from "@/apiClient.ts";

type ReviewTab = "holidays" | "cancellations" | "transfers";

function formatHours(hours?: number) {
    return `${(hours ?? 0).toFixed(2)} h`;
}

export function AccountantPage() {
    const [activeTab, setActiveTab] = useState<ReviewTab>("holidays");

    const [holidays, setHolidays] = useState<HolidayRequestDto[]>([]);
    const [cancellations, setCancellations] =
        useState<HolidayCancellationRequestDto[]>([]);
    const [transfers, setTransfers] =
        useState<HolidayTransferRequestDto[]>([]);

    const [loading, setLoading] = useState(true);
    const [error, setError] = useState("");

    async function loadPending() {
        setLoading(true);
        setError("");

        try {
            const [
                holidayResponse,
                cancellationResponse,
                transferResponse
            ] = await Promise.all([
                api.api.accountantHolidayRequestGetPendingRequests(),
                api.api.accountantHolidayRequestGetPendingCancellations(),
                api.api.accountantHolidayTransferGetPendingTransfers()
            ]);

            setHolidays(holidayResponse.data);
            setCancellations(cancellationResponse.data);
            setTransfers(transferResponse.data);

        } catch (error) {
            console.error(error);
            setError("Unable to load pending requests.");
        } finally {
            setLoading(false);
        }
    }

    useEffect(() => {
        void loadPending();
    }, []);

    const tabs: {
        id: ReviewTab;
        label: string;
        count: number;
    }[] = [
        {
            id: "holidays",
            label: "Holiday requests",
            count: holidays.length
        },
        {
            id: "cancellations",
            label: "Cancellations",
            count: cancellations.length
        },
        {
            id: "transfers",
            label: "Transfers",
            count: transfers.length
        }
    ];

    return (
        <section className="panel">
            <div className="section-heading">
                <div>
                    <h2>Pending approvals</h2>
                    <p>
                        Review employee holiday requests,
                        cancellations and transfers.
                    </p>
                </div>

                <button
                    type="button"
                    className="button secondary"
                    onClick={() => void loadPending()}
                    disabled={loading}
                >
                    Refresh
                </button>
            </div>

            <div className="tabs" aria-label="Review categories">
                {tabs.map(tab => (
                    <button
                        key={tab.id}
                        type="button"
                        className={activeTab === tab.id ? "active" : ""}
                        aria-pressed={activeTab === tab.id}
                        onClick={() => setActiveTab(tab.id)}
                    >
                        {tab.label} ({tab.count})
                    </button>
                ))}
            </div>

            {loading && (
                <p className="loading-state">
                    Loading pending requests...
                </p>
            )}

            {error && (
                <p role="alert" className="status status-rejected">
                    {error}
                </p>
            )}

            {!loading && !error && (
                <>
                    {/* HOLIDAY REQUESTS */}

                    {activeTab === "holidays" && (
                        holidays.length === 0 ? (
                            <p className="empty-state">
                                No pending holiday requests.
                            </p>
                        ) : (
                            <div className="table-wrapper">
                                <table>
                                    <thead>
                                    <tr>
                                        <th>Employee ID</th>
                                        <th>Period</th>
                                        <th>Account</th>
                                        <th>Hours</th>
                                        <th>Comment</th>
                                        <th>Status</th>
                                    </tr>
                                    </thead>

                                    <tbody>
                                    {holidays.map(request => (
                                        <tr key={request.holidayRequestId}>
                                            <td>{request.userId}</td>

                                            <td>
                                                {request.startDate}
                                                {" – "}
                                                {request.endDate}
                                            </td>

                                            <td>
                                                {request.accountType === "STATUTORY"
                                                    ? "Statutory"
                                                    : "Sixth week"}
                                            </td>

                                            <td>
                                                {formatHours(
                                                    request.requestedHours
                                                )}
                                            </td>

                                            <td>
                                                {request.comment || "—"}
                                            </td>

                                            <td>
                                                    <span className="status status-pending">
                                                        {request.status}
                                                    </span>
                                            </td>
                                        </tr>
                                    ))}
                                    </tbody>
                                </table>
                            </div>
                        )
                    )}

                    {/* CANCELLATIONS */}

                    {activeTab === "cancellations" && (
                        cancellations.length === 0 ? (
                            <p className="empty-state">
                                No pending cancellations.
                            </p>
                        ) : (
                            <div className="table-wrapper">
                                <table>
                                    <thead>
                                    <tr>
                                        <th>Employee ID</th>
                                        <th>Holiday request ID</th>
                                        <th>Reason</th>
                                        <th>Status</th>
                                    </tr>
                                    </thead>

                                    <tbody>
                                    {cancellations.map(cancellation => (
                                        <tr
                                            key={
                                                cancellation.holidayCancellationRequestId
                                            }
                                        >
                                            <td>
                                                {cancellation.userId}
                                            </td>

                                            <td>
                                                {cancellation.holidayRequestId}
                                            </td>

                                            <td>
                                                {cancellation.reason || "—"}
                                            </td>

                                            <td>
                                                    <span className="status status-pending">
                                                        {cancellation.status}
                                                    </span>
                                            </td>
                                        </tr>
                                    ))}
                                    </tbody>
                                </table>
                            </div>
                        )
                    )}

                    {/* TRANSFERS */}

                    {activeTab === "transfers" && (
                        transfers.length === 0 ? (
                            <p className="empty-state">
                                No pending holiday transfers.
                            </p>
                        ) : (
                            <div className="table-wrapper">
                                <table>
                                    <thead>
                                    <tr>
                                        <th>Employee ID</th>
                                        <th>Account</th>
                                        <th>Hours</th>
                                        <th>Reason</th>
                                        <th>Status</th>
                                    </tr>
                                    </thead>

                                    <tbody>
                                    {transfers.map(transfer => (
                                        <tr
                                            key={
                                                transfer.holidayTransferRequestId
                                            }
                                        >
                                            <td>
                                                {transfer.userId}
                                            </td>

                                            <td>
                                                {transfer.accountType === "STATUTORY"
                                                    ? "Statutory"
                                                    : "Sixth week"}
                                            </td>

                                            <td>
                                                {formatHours(
                                                    transfer.requestedHours
                                                )}
                                            </td>

                                            <td>
                                                {transfer.reason || "—"}
                                            </td>

                                            <td>
                                                    <span className="status status-pending">
                                                        {transfer.status}
                                                    </span>
                                            </td>
                                        </tr>
                                    ))}
                                    </tbody>
                                </table>
                            </div>
                        )
                    )}
                </>
            )}
        </section>
    );
}