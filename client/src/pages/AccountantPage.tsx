import { useEffect, useState } from "react";
import toast from "react-hot-toast";

import type {
    HolidayRequestDto,
    HolidayCancellationRequestDto,
    HolidayTransferRequestDto,
    HolidayFundingPreviewDto
} from "../../Api.ts";

import { api } from "@/apiClient.ts";
import { AccountantEmployees } from "@/components/AccountantEmployees.tsx";

type ReviewTab = "holidays" | "cancellations" | "transfers" | "employees";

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

    const [selectedHolidayId, setSelectedHolidayId] = useState<string | null>(null);
    const [funding, setFunding] = useState<HolidayFundingPreviewDto | null>(null);
    const [loadingFunding, setLoadingFunding] = useState(false);
    const [fundingError, setFundingError] = useState(false);
    const [authorizeDebt, setAuthorizeDebt] = useState(false);
    const [reviewComment, setReviewComment] = useState("");
    const [submittingDecision, setSubmittingDecision] = useState(false);

    async function loadPending() {
        setLoading(true);
        setError("");

        try {
            const [holidayResponse, cancellationResponse, transferResponse] =
                await Promise.all([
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

    useEffect(() => {
        if (!selectedHolidayId) {
            setFunding(null);
            return;
        }

        let active = true;

        setFunding(null);
        setFundingError(false);
        setLoadingFunding(true);

        api.api.accountantHolidayRequestGetFundingPreview(selectedHolidayId)
            .then(response => {
                if (active) setFunding(response.data);
            })
            .catch(error => {
                if (active) {
                    console.error(error);
                    setFundingError(true);
                }
            })
            .finally(() => {
                if (active) setLoadingFunding(false);
            });

        return () => {
            active = false;
        };
    }, [selectedHolidayId]);

    const selectedHoliday = holidays.find(
        request => request.holidayRequestId === selectedHolidayId
    );

    const [selectedCancellationId, setSelectedCancellationId] = useState<string | null>(null);
    const [cancellationReviewComment, setCancellationReviewComment] = useState("");

    const selectedCancellation = cancellations.find(
        cancellation => cancellation.holidayCancellationRequestId === selectedCancellationId
    );

    const [selectedTransferId, setSelectedTransferId] = useState<string | null>(null);
    const [writtenAgreementReference, setWrittenAgreementReference] = useState("");
    const [transferReviewComment, setTransferReviewComment] = useState("");

    const selectedTransfer = transfers.find(
        transfer => transfer.holidayTransferRequestId === selectedTransferId
    );

    function selectCancellation(cancellationId: string) {
        setSelectedCancellationId(cancellationId);
        setCancellationReviewComment("");
    }

    async function handleCancellationDecision(decision: "approve" | "reject") {
        if (!selectedCancellationId || submittingDecision) return;

        setSubmittingDecision(true);

        try {
            const dto = { reviewComment: cancellationReviewComment.trim() || null };

            if (decision === "approve") {
                await api.api.accountantHolidayRequestApproveCancellation(
                    selectedCancellationId, dto
                );
            } else {
                await api.api.accountantHolidayRequestRejectCancellation(
                    selectedCancellationId, dto
                );
            }

            toast.success(
                decision === "approve"
                    ? "Holiday cancellation approved."
                    : "Holiday cancellation rejected."
            );

            setSelectedCancellationId(null);
            setCancellationReviewComment("");
            await loadPending();
        } catch (error) {
            console.error(error);

            const message = error instanceof Response
                ? (error as Response & { error?: { title?: string } }).error?.title
                : null;

            toast.error(message || "Unable to process cancellation request.");
        } finally {
            setSubmittingDecision(false);
        }
    }

    function selectTransfer(transferId: string) {
        setSelectedTransferId(transferId);
        setWrittenAgreementReference("");
        setTransferReviewComment("");
    }

    async function handleTransferDecision(decision: "approve" | "reject") {
        if (!selectedTransferId || submittingDecision) return;

        const agreement = writtenAgreementReference.trim();
        if (decision === "approve" && !agreement) {
            toast.error("A written agreement reference is required for approval.");
            return;
        }

        setSubmittingDecision(true);

        try {
            const reviewComment = transferReviewComment.trim() || null;

            if (decision === "approve") {
                await api.api.accountantHolidayTransferApproveTransfer(
                    selectedTransferId,
                    { writtenAgreementReference: agreement, reviewComment }
                );
            } else {
                await api.api.accountantHolidayTransferRejectTransfer(
                    selectedTransferId,
                    { reviewComment }
                );
            }

            toast.success(
                decision === "approve"
                    ? "Holiday transfer approved."
                    : "Holiday transfer rejected."
            );

            setSelectedTransferId(null);
            setWrittenAgreementReference("");
            setTransferReviewComment("");
            await loadPending();
        } catch (error) {
            console.error(error);

            const message = error instanceof Response
                ? (error as Response & { error?: { title?: string } }).error?.title
                : null;

            toast.error(message || "Unable to process holiday transfer.");
        } finally {
            setSubmittingDecision(false);
        }
    }

    function selectHoliday(requestId: string) {
        setSelectedHolidayId(requestId);
        setFunding(null);
        setFundingError(false);
        setAuthorizeDebt(false);
        setReviewComment("");
    }

    async function handleHolidayDecision(decision: "approve" | "reject") {
        if (!selectedHolidayId || submittingDecision) return;

        if (decision === "approve") {
            if (!funding) {
                toast.error("Funding information is required before approval.");
                return;
            }

            if (funding.requiresDebt && !authorizeDebt) {
                toast.error("Explicit debt authorization is required.");
                return;
            }
        }

        setSubmittingDecision(true);

        try {
            if (decision === "approve") {
                await api.api.accountantHolidayRequestApproveRequest(
                    selectedHolidayId,
                    {
                        authorizeDebt: Boolean(funding?.requiresDebt && authorizeDebt),
                        reviewComment: reviewComment.trim() || null
                    }
                );
            } else {
                await api.api.accountantHolidayRequestRejectRequest(
                    selectedHolidayId,
                    { reviewComment: reviewComment.trim() || null }
                );
            }

            toast.success(
                decision === "approve"
                    ? "Holiday request approved."
                    : "Holiday request rejected."
            );

            setSelectedHolidayId(null);
            setFunding(null);
            setAuthorizeDebt(false);
            setReviewComment("");
            await loadPending();
        } catch (error) {
            console.error(error);

            const message = error instanceof Response
                ? (error as Response & { error?: { title?: string } }).error?.title
                : null;

            toast.error(message || "Unable to process holiday request.");
        } finally {
            setSubmittingDecision(false);
        }
    }

    const tabs: { id: ReviewTab; label: string; count?: number }[] = [
        { id: "holidays", label: "Holiday requests", count: holidays.length },
        { id: "cancellations", label: "Cancellations", count: cancellations.length },
        { id: "transfers", label: "Transfers", count: transfers.length },
        { id: "employees", label: "Employees" }
    ];

    return (
        <section className="panel">
            <div className="section-heading">
                <div>
                    <h2>{activeTab === "employees" ? "Employee directory" : "Pending approvals"}</h2>
                    <p>{activeTab === "employees"
                        ? "View employees and their organizational email addresses."
                        : "Review employee holiday requests, cancellations and transfers."}</p>
                </div>

                {activeTab !== "employees" && (
                    <button
                        type="button"
                        className="button secondary"
                        onClick={() => void loadPending()}
                        disabled={loading || submittingDecision}
                    >
                        Refresh
                    </button>
                )}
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
                        {tab.label}{tab.count !== undefined ? ` (${tab.count})` : ""}
                    </button>
                ))}
            </div>

            {activeTab !== "employees" && loading && (
                <p className="loading-state">Loading pending requests...</p>
            )}

            {activeTab !== "employees" && error && (
                <p role="alert" className="status status-rejected">{error}</p>
            )}

            {!loading && !error && (
                <>
                    {activeTab === "holidays" && (
                        holidays.length === 0 ? (
                            <p className="empty-state">No pending holiday requests.</p>
                        ) : (
                            <div className="table-wrapper">
                                <table>
                                    <thead>
                                    <tr>
                                        <th>Employee</th>
                                        <th>Period</th>
                                        <th>Account</th>
                                        <th>Hours</th>
                                        <th>Comment</th>
                                        <th>Status</th>
                                        <th>Action</th>
                                    </tr>
                                    </thead>
                                    <tbody>
                                    {holidays.map(request => (
                                        <tr key={request.holidayRequestId}>
                                            <td>{request.employeeUsername ?? "—"}</td>
                                            <td>{request.startDate} – {request.endDate}</td>
                                            <td>
                                                {request.accountType === "STATUTORY"
                                                    ? "Statutory"
                                                    : "Sixth week"}
                                            </td>
                                            <td>{formatHours(request.requestedHours)}</td>
                                            <td>{request.comment || "—"}</td>
                                            <td>
                                                    <span className="status status-pending">
                                                        {request.status}
                                                    </span>
                                            </td>
                                            <td>
                                                <button
                                                    type="button"
                                                    className="button secondary"
                                                    disabled={!request.holidayRequestId || submittingDecision}
                                                    onClick={() => {
                                                        if (request.holidayRequestId) {
                                                            selectHoliday(request.holidayRequestId);
                                                        }
                                                    }}
                                                >
                                                    Review
                                                </button>
                                            </td>
                                        </tr>
                                    ))}
                                    </tbody>
                                </table>
                            </div>
                        )
                    )}

                    {activeTab === "holidays" && selectedHoliday && (
                        <div style={{ marginTop: 24 }}>
                            <hr />

                            <div className="section-heading">
                                <div>
                                    <h2>Review holiday request</h2>
                                    <p>
                                        {selectedHoliday.employeeUsername ?? "Employee"}
                                        {" · "}
                                        {selectedHoliday.startDate} – {selectedHoliday.endDate}
                                    </p>
                                </div>

                                <button
                                    type="button"
                                    className="button secondary"
                                    onClick={() => setSelectedHolidayId(null)}
                                    disabled={submittingDecision}
                                >
                                    Close
                                </button>
                            </div>

                            {loadingFunding && (
                                <p className="loading-state">
                                    Calculating current holiday funding...
                                </p>
                            )}

                            {fundingError && (
                                <p role="alert" className="status status-rejected">
                                    Unable to calculate funding. Approval is unavailable.
                                    You can still reject the request.
                                </p>
                            )}

                            {funding && (
                                <>
                                    <div className="table-wrapper">
                                        <table>
                                            <tbody>
                                            <tr>
                                                <th scope="row">Requested hours</th>
                                                <td>{formatHours(funding.deduction?.totalHours)}</td>
                                            </tr>
                                            <tr>
                                                <th scope="row">Working days</th>
                                                <td>{funding.deduction?.workingDays ?? 0}</td>
                                            </tr>
                                            <tr>
                                                <th scope="row">Projected balance</th>
                                                <td>{formatHours(funding.balanceAfterRequestHours)}</td>
                                            </tr>
                                            <tr>
                                                <th scope="row">Debt required</th>
                                                <td>{funding.requiresDebt ? "Yes" : "No"}</td>
                                            </tr>
                                            {funding.requiresDebt && (
                                                <>
                                                    <tr>
                                                        <th scope="row">Maximum debt</th>
                                                        <td>{formatHours(funding.peakDebtHours)}</td>
                                                    </tr>
                                                    <tr>
                                                        <th scope="row">Permitted debt</th>
                                                        <td>{formatHours(funding.debtLimitHours)}</td>
                                                    </tr>
                                                </>
                                            )}
                                            </tbody>
                                        </table>
                                    </div>

                                    {funding.requiresDebt && (
                                        <div className="form-field">
                                            <label>
                                                <input
                                                    type="checkbox"
                                                    style={{ width: "auto", minHeight: "auto" }}
                                                    checked={authorizeDebt}
                                                    disabled={submittingDecision}
                                                    onChange={event =>
                                                        setAuthorizeDebt(event.target.checked)
                                                    }
                                                />
                                                {" "}I explicitly authorize this holiday debt.
                                            </label>
                                        </div>
                                    )}
                                </>
                            )}

                            <div className="form-field">
                                <label htmlFor="holiday-review-comment">
                                    Review comment (optional)
                                </label>
                                <textarea
                                    id="holiday-review-comment"
                                    value={reviewComment}
                                    disabled={submittingDecision}
                                    onChange={event => setReviewComment(event.target.value)}
                                    placeholder="Reason or additional information..."
                                />
                            </div>

                            <div className="form-actions">
                                <button
                                    type="button"
                                    className="button secondary"
                                    disabled={submittingDecision}
                                    onClick={() => void handleHolidayDecision("reject")}
                                >
                                    Reject
                                </button>

                                <button
                                    type="button"
                                    disabled={
                                        submittingDecision ||
                                        loadingFunding ||
                                        !funding ||
                                        (funding.requiresDebt && !authorizeDebt)
                                    }
                                    onClick={() => void handleHolidayDecision("approve")}
                                >
                                    {submittingDecision ? "Processing..." : "Approve holiday"}
                                </button>
                            </div>
                        </div>
                    )}

                    {activeTab === "cancellations" && (
                        cancellations.length === 0 ? (
                            <p className="empty-state">No pending cancellations.</p>
                        ) : (
                            <div className="table-wrapper">
                                <table>
                                    <thead>
                                    <tr>
                                        <th>Employee</th>
                                        <th>Holiday period</th>
                                        <th>Reason</th>
                                        <th>Status</th>
                                        <th>Action</th>
                                    </tr>
                                    </thead>
                                    <tbody>
                                    {cancellations.map(cancellation => (
                                        <tr key={cancellation.holidayCancellationRequestId}>
                                            <td>{cancellation.employeeUsername ?? "—"}</td>
                                            <td>
                                                {cancellation.holidayStartDate ?? "—"}
                                                {" – "}
                                                {cancellation.holidayEndDate ?? "—"}
                                            </td>
                                            <td>{cancellation.reason || "—"}</td>
                                            <td>
                                                    <span className="status status-pending">
                                                        {cancellation.status}
                                                    </span>
                                            </td>
                                            <td>
                                                <button
                                                    type="button"
                                                    className="button secondary"
                                                    disabled={!cancellation.holidayCancellationRequestId || submittingDecision}
                                                    onClick={() => {
                                                        if (cancellation.holidayCancellationRequestId) {
                                                            selectCancellation(cancellation.holidayCancellationRequestId);
                                                        }
                                                    }}
                                                >
                                                    Review
                                                </button>
                                            </td>
                                        </tr>
                                    ))}
                                    </tbody>
                                </table>
                            </div>
                        )
                    )}

                    {activeTab === "cancellations" && selectedCancellation && (
                        <div style={{ marginTop: 24 }}>
                            <hr />

                            <div className="section-heading">
                                <div>
                                    <h2>Review cancellation</h2>
                                    <p>
                                        {selectedCancellation.employeeUsername ?? "Employee"}
                                        {" · "}
                                        {selectedCancellation.holidayStartDate ?? "—"}
                                        {" – "}
                                        {selectedCancellation.holidayEndDate ?? "—"}
                                    </p>
                                </div>

                                <button
                                    type="button"
                                    className="button secondary"
                                    onClick={() => setSelectedCancellationId(null)}
                                    disabled={submittingDecision}
                                >
                                    Close
                                </button>
                            </div>

                            <p className="muted">
                                Employee reason: {selectedCancellation.reason || "Not provided"}
                            </p>
                            <p className="muted" style={{ marginTop: 8 }}>
                                Approval restores the deducted holiday hours and cancels
                                the original holiday. The holiday must not have started.
                            </p>

                            <div className="form-field" style={{ marginTop: 18 }}>
                                <label htmlFor="cancellation-review-comment">
                                    Review comment (optional)
                                </label>
                                <textarea
                                    id="cancellation-review-comment"
                                    value={cancellationReviewComment}
                                    disabled={submittingDecision}
                                    onChange={event => setCancellationReviewComment(event.target.value)}
                                    placeholder="Reason or additional information..."
                                />
                            </div>

                            <div className="form-actions">
                                <button
                                    type="button"
                                    className="button secondary"
                                    disabled={submittingDecision}
                                    onClick={() => void handleCancellationDecision("reject")}
                                >
                                    Reject cancellation
                                </button>

                                <button
                                    type="button"
                                    disabled={submittingDecision}
                                    onClick={() => void handleCancellationDecision("approve")}
                                >
                                    {submittingDecision ? "Processing..." : "Approve cancellation"}
                                </button>
                            </div>
                        </div>
                    )}

                    {activeTab === "transfers" && (
                        transfers.length === 0 ? (
                            <p className="empty-state">No pending holiday transfers.</p>
                        ) : (
                            <div className="table-wrapper">
                                <table>
                                    <thead>
                                    <tr>
                                        <th>Employee</th>
                                        <th>Account</th>
                                        <th>Hours</th>
                                        <th>Reason</th>
                                        <th>Status</th>
                                        <th>Action</th>
                                    </tr>
                                    </thead>
                                    <tbody>
                                    {transfers.map(transfer => (
                                        <tr key={transfer.holidayTransferRequestId}>
                                            <td>{transfer.employeeUsername ?? "—"}</td>
                                            <td>
                                                {transfer.accountType === "STATUTORY"
                                                    ? "Statutory"
                                                    : "Sixth week"}
                                            </td>
                                            <td>{formatHours(transfer.requestedHours)}</td>
                                            <td>{transfer.reason || "—"}</td>
                                            <td>
                                                <span className="status status-pending">
                                                    {transfer.status}
                                                </span>
                                            </td>
                                            <td>
                                                <button
                                                    type="button"
                                                    className="button secondary"
                                                    disabled={!transfer.holidayTransferRequestId || submittingDecision}
                                                    onClick={() => {
                                                        if (transfer.holidayTransferRequestId) {
                                                            selectTransfer(transfer.holidayTransferRequestId);
                                                        }
                                                    }}
                                                >
                                                    Review
                                                </button>
                                            </td>
                                        </tr>
                                    ))}
                                    </tbody>
                                </table>
                            </div>
                        )
                    )}

                    {activeTab === "transfers" && selectedTransfer && (
                        <div style={{ marginTop: 24 }}>
                            <hr />

                            <div className="section-heading">
                                <div>
                                    <h2>Review holiday transfer</h2>
                                    <p>
                                        {selectedTransfer.employeeUsername ?? "Employee"}
                                        {" · "}
                                        {selectedTransfer.accountType === "STATUTORY"
                                            ? "Statutory"
                                            : "Sixth week"}
                                        {" · "}
                                        {formatHours(selectedTransfer.requestedHours)}
                                    </p>
                                </div>

                                <button
                                    type="button"
                                    className="button secondary"
                                    onClick={() => setSelectedTransferId(null)}
                                    disabled={submittingDecision}
                                >
                                    Close
                                </button>
                            </div>

                            <p className="muted">
                                Employee reason: {selectedTransfer.reason || "Not provided"}
                            </p>
                            <p className="muted" style={{ marginTop: 8 }}>
                                Approval rechecks transfer eligibility and records the
                                corresponding account entries. A written agreement is required.
                            </p>

                            <div className="form-field" style={{ marginTop: 18 }}>
                                <label htmlFor="transfer-agreement-reference">
                                    Written agreement reference (required for approval)
                                </label>
                                <input
                                    id="transfer-agreement-reference"
                                    type="text"
                                    value={writtenAgreementReference}
                                    disabled={submittingDecision}
                                    onChange={event =>
                                        setWrittenAgreementReference(event.target.value)
                                    }
                                    placeholder="Agreement document or reference"
                                />
                            </div>

                            <div className="form-field">
                                <label htmlFor="transfer-review-comment">
                                    Review comment (optional)
                                </label>
                                <textarea
                                    id="transfer-review-comment"
                                    value={transferReviewComment}
                                    disabled={submittingDecision}
                                    onChange={event => setTransferReviewComment(event.target.value)}
                                    placeholder="Reason or additional information..."
                                />
                            </div>

                            <div className="form-actions">
                                <button
                                    type="button"
                                    className="button secondary"
                                    disabled={submittingDecision}
                                    onClick={() => void handleTransferDecision("reject")}
                                >
                                    Reject transfer
                                </button>

                                <button
                                    type="button"
                                    disabled={submittingDecision || !writtenAgreementReference.trim()}
                                    onClick={() => void handleTransferDecision("approve")}
                                >
                                    {submittingDecision ? "Processing..." : "Approve transfer"}
                                </button>
                            </div>
                        </div>
                    )}
                </>
            )}

            {activeTab === "employees" && <AccountantEmployees />}
        </section>
    );
}
