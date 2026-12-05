import { useEffect, useState, type FormEvent } from "react";
import toast from "react-hot-toast";

import type {
    HolidayRequestDto,
    HolidayCancellationRequestDto,
    HolidayAccountDto,
    HolidayTransferPreviewDto,
    HolidayTransferRequestDto
} from "../../Api.ts";

import { api } from "@/apiClient.ts";

function formatHours(hours?: number) {
    return `${(hours ?? 0).toFixed(2)} h`;
}

function errorMessage(error: unknown, fallback: string) {
    console.error(error);

    return error instanceof Response
        ? (error as Response & {
        error?: { title?: string }
    }).error?.title || fallback
        : fallback;
}

// ==========================================
// HOLIDAY CANCELLATIONS
// ==========================================

type CancellationProps = {
    requests: HolidayRequestDto[];
    today: string;
};

export function HolidayCancellations({
                                         requests,
                                         today
                                     }: CancellationProps) {
    const [cancellations, setCancellations] =
        useState<HolidayCancellationRequestDto[]>([]);

    const [requestId, setRequestId] = useState("");
    const [reason, setReason] = useState("");

    const [loading, setLoading] = useState(true);
    const [submitting, setSubmitting] = useState(false);

    async function loadCancellations() {
        setLoading(true);

        try {
            const response =
                await api.api.holidayRequestGetMyCancellations();

            setCancellations(response.data);
        } catch (error) {
            toast.error(errorMessage(
                error,
                "Unable to load cancellation history."
            ));
        } finally {
            setLoading(false);
        }
    }

    useEffect(() => {
        void loadCancellations();
    }, []);

    const eligibleRequests = requests.filter(request =>
        request.status === "Approved" &&
        request.startDate &&
        request.startDate > today &&
        request.holidayRequestId &&
        !cancellations.some(c =>
            c.holidayRequestId === request.holidayRequestId &&
            c.status === "Pending"
        )
    );

    async function handleSubmit(event: FormEvent<HTMLFormElement>) {
        event.preventDefault();

        if (!requestId || submitting) return;

        setSubmitting(true);

        try {
            await api.api.holidayRequestRequestCancellation(
                requestId,
                { reason: reason.trim() || null }
            );

            toast.success("Cancellation request submitted.");

            setRequestId("");
            setReason("");

            await loadCancellations();
        } catch (error) {
            toast.error(errorMessage(
                error,
                "Unable to request cancellation."
            ));
        } finally {
            setSubmitting(false);
        }
    }

    return (
        <section aria-labelledby="cancellations-heading">
            <hr />

            <div className="section-heading">
                <div>
                    <h2 id="cancellations-heading">
                        Holiday cancellations
                    </h2>
                    <p>
                        Request cancellation of an approved
                        holiday before it begins.
                    </p>
                </div>
            </div>

            <form onSubmit={handleSubmit}>
                <div className="form-field">
                    <label htmlFor="cancellation-holiday">
                        Approved holiday
                    </label>

                    <select
                        id="cancellation-holiday"
                        value={requestId}
                        onChange={event =>
                            setRequestId(event.target.value)
                        }
                        disabled={submitting || loading}
                        required
                    >
                        <option value="">
                            Select a holiday
                        </option>

                        {eligibleRequests.map(request => (
                            <option
                                key={request.holidayRequestId}
                                value={request.holidayRequestId}
                            >
                                {request.startDate} – {request.endDate}
                            </option>
                        ))}
                    </select>
                </div>

                <div className="form-field">
                    <label htmlFor="cancellation-reason">
                        Reason (optional)
                    </label>

                    <textarea
                        id="cancellation-reason"
                        value={reason}
                        onChange={event =>
                            setReason(event.target.value)
                        }
                        disabled={submitting}
                    />
                </div>

                <div className="form-actions">
                    <button
                        type="submit"
                        disabled={!requestId || submitting}
                    >
                        {submitting
                            ? "Submitting..."
                            : "Request cancellation"}
                    </button>
                </div>
            </form>

            <div className="section-heading">
                <h2>Cancellation history</h2>

                <button
                    type="button"
                    className="button secondary"
                    onClick={() => void loadCancellations()}
                    disabled={loading}
                >
                    Refresh
                </button>
            </div>

            {loading ? (
                <p className="loading-state">
                    Loading cancellations...
                </p>
            ) : cancellations.length === 0 ? (
                <p className="empty-state">
                    No cancellation requests.
                </p>
            ) : (
                <div className="table-wrapper">
                    <table>
                        <thead>
                        <tr>
                            <th>Holiday period</th>
                            <th>Status</th>
                            <th>Reason</th>
                            <th>Review comment</th>
                        </tr>
                        </thead>

                        <tbody>
                        {cancellations.map(cancellation => {
                            const original = requests.find(r =>
                                r.holidayRequestId ===
                                cancellation.holidayRequestId
                            );

                            return (
                                <tr
                                    key={
                                        cancellation
                                            .holidayCancellationRequestId
                                    }
                                >
                                    <td>
                                        {original
                                            ? `${original.startDate} – ${original.endDate}`
                                            : "—"}
                                    </td>

                                    <td>
                                            <span
                                                className={`status status-${cancellation.status?.toLowerCase()}`}
                                            >
                                                {cancellation.status}
                                            </span>
                                    </td>

                                    <td>
                                        {cancellation.reason || "—"}
                                    </td>

                                    <td>
                                        {cancellation.reviewComment || "—"}
                                    </td>
                                </tr>
                            );
                        })}
                        </tbody>
                    </table>
                </div>
            )}
        </section>
    );
}

// ==========================================
// HOLIDAY TRANSFERS
// ==========================================

export function HolidayTransfers() {
    const [accounts, setAccounts] = useState<HolidayAccountDto[]>([]);
    const [transfers, setTransfers] =
        useState<HolidayTransferRequestDto[]>([]);

    const [sourceId, setSourceId] = useState("");
    const [preview, setPreview] =
        useState<HolidayTransferPreviewDto | null>(null);

    const [hours, setHours] = useState("");
    const [reason, setReason] = useState("");

    const [loading, setLoading] = useState(true);
    const [checking, setChecking] = useState(false);
    const [submitting, setSubmitting] = useState(false);

    async function loadTransfers() {
        setLoading(true);

        try {
            const [accountsResponse, transfersResponse] =
                await Promise.all([
                    api.api.holidayAccountGetMyAccounts(),
                    api.api.holidayTransferGetMyTransfers()
                ]);

            setAccounts(accountsResponse.data);
            setTransfers(transfersResponse.data);
        } catch (error) {
            toast.error(errorMessage(
                error,
                "Unable to load holiday transfer information."
            ));
        } finally {
            setLoading(false);
        }
    }

    useEffect(() => {
        void loadTransfers();
    }, []);

    async function handlePreview() {
        if (!sourceId || checking) return;

        setChecking(true);
        setPreview(null);

        try {
            const response =
                await api.api.holidayTransferPreviewTransfer(sourceId);

            setPreview(response.data);
        } catch (error) {
            toast.error(errorMessage(
                error,
                "Unable to preview holiday transfer."
            ));
        } finally {
            setChecking(false);
        }
    }

    async function handleSubmit(event: FormEvent<HTMLFormElement>) {
        event.preventDefault();

        if (!sourceId || !preview || submitting) return;

        const amount = Number(hours);

        if (
            !/^\d+(\.\d{1,2})?$/.test(hours.trim()) ||
            !Number.isFinite(amount) ||
            amount <= 0 ||
            amount > (preview.maximumTransferableHours ?? 0)
        ) {
            toast.error("Enter a valid transferable amount.");
            return;
        }

        setSubmitting(true);

        try {
            await api.api.holidayTransferSubmitTransfer({
                sourceHolidayAccountId: sourceId,
                requestedHours: amount,
                reason: reason.trim() || null
            });

            toast.success("Holiday transfer request submitted.");

            setSourceId("");
            setHours("");
            setReason("");
            setPreview(null);

            await loadTransfers();
        } catch (error) {
            toast.error(errorMessage(
                error,
                "Unable to submit holiday transfer."
            ));
        } finally {
            setSubmitting(false);
        }
    }

    return (
        <section aria-labelledby="transfers-heading">
            <hr />

            <div className="section-heading">
                <div>
                    <h2 id="transfers-heading">
                        Holiday transfers
                    </h2>
                    <p>
                        Request transfer of eligible unused
                        holiday entitlement.
                    </p>
                </div>
            </div>

            <form onSubmit={handleSubmit}>
                <div className="form-field">
                    <label htmlFor="transfer-account">
                        Source holiday account
                    </label>

                    <select
                        id="transfer-account"
                        value={sourceId}
                        disabled={loading || checking || submitting}
                        onChange={event => {
                            setSourceId(event.target.value);
                            setPreview(null);
                            setHours("");
                        }}
                    >
                        <option value="">
                            Select an account
                        </option>

                        {accounts.map(account => (
                            <option
                                key={account.holidayAccountId}
                                value={account.holidayAccountId}
                            >
                                {account.accountType === "STATUTORY"
                                    ? "Statutory"
                                    : "Sixth week"}
                                {" — "}
                                {account.earningPeriodStart}
                                {" to "}
                                {account.earningPeriodEnd}
                            </option>
                        ))}
                    </select>
                </div>

                <div className="form-actions">
                    <button
                        type="button"
                        className="button secondary"
                        onClick={handlePreview}
                        disabled={!sourceId || checking || submitting}
                    >
                        {checking
                            ? "Checking..."
                            : "Check transferable hours"}
                    </button>
                </div>

                {preview && (
                    <>
                        <div className="table-wrapper">
                            <table>
                                <tbody>
                                <tr>
                                    <th scope="row">
                                        Remaining entitlement
                                    </th>
                                    <td>
                                        {formatHours(
                                            preview.projectedRemainingHours
                                        )}
                                    </td>
                                </tr>

                                <tr>
                                    <th scope="row">
                                        Maximum transferable
                                    </th>
                                    <td>
                                        <strong>
                                            {formatHours(
                                                preview.maximumTransferableHours
                                            )}
                                        </strong>
                                    </td>
                                </tr>

                                <tr>
                                    <th scope="row">
                                        Transfer deadline
                                    </th>
                                    <td>
                                        {preview.transferDeadline}
                                    </td>
                                </tr>
                                </tbody>
                            </table>
                        </div>

                        {!preview.transfersAllowed ? (
                            <p className="status status-rejected">
                                Holiday transfers are disabled
                                by company rules.
                            </p>
                        ) : (preview.maximumTransferableHours ?? 0) <= 0 ? (
                            <p className="status status-pending">
                                No transferable hours are currently available.
                            </p>
                        ) : (
                            <>
                                <div className="form-field">
                                    <label htmlFor="transfer-hours">
                                        Hours to transfer
                                    </label>

                                    <input
                                        id="transfer-hours"
                                        type="number"
                                        min="0.01"
                                        max={preview.maximumTransferableHours}
                                        step="0.01"
                                        value={hours}
                                        disabled={submitting}
                                        onChange={event =>
                                            setHours(event.target.value)
                                        }
                                        required
                                    />
                                </div>

                                <div className="form-field">
                                    <label htmlFor="transfer-reason">
                                        Reason (optional)
                                    </label>

                                    <textarea
                                        id="transfer-reason"
                                        value={reason}
                                        disabled={submitting}
                                        onChange={event =>
                                            setReason(event.target.value)
                                        }
                                    />
                                </div>

                                <div className="form-actions">
                                    <button
                                        type="submit"
                                        disabled={submitting}
                                    >
                                        {submitting
                                            ? "Submitting..."
                                            : "Request transfer"}
                                    </button>
                                </div>
                            </>
                        )}
                    </>
                )}
            </form>

            <div className="section-heading">
                <h2>Transfer history</h2>

                <button
                    type="button"
                    className="button secondary"
                    onClick={() => void loadTransfers()}
                    disabled={loading}
                >
                    Refresh
                </button>
            </div>

            {loading ? (
                <p className="loading-state">
                    Loading transfers...
                </p>
            ) : transfers.length === 0 ? (
                <p className="empty-state">
                    No holiday transfer requests.
                </p>
            ) : (
                <div className="table-wrapper">
                    <table>
                        <thead>
                        <tr>
                            <th>Account</th>
                            <th>Hours</th>
                            <th>Status</th>
                            <th>Review comment</th>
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
                                        <span
                                            className={`status status-${transfer.status?.toLowerCase()}`}
                                        >
                                            {transfer.status}
                                        </span>
                                </td>

                                <td>
                                    {transfer.reviewComment ||
                                        transfer.writtenAgreementReference ||
                                        "—"}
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