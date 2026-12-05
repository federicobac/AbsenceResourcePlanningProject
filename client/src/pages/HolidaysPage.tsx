import {useState, type FormEvent, useEffect} from "react";
import toast from "react-hot-toast";

import type {
    CreateHolidayRequestRequestDto,
    HolidayFundingPreviewDto, HolidayRequestDto
} from "../../Api.ts";

import {api} from "@/apiClient.ts";
import {HolidayCancellations, HolidayTransfers} from "@/components/HolidayActions.tsx";

function formatHours(hours?: number) {
    return `${(hours ?? 0).toFixed(2)} h`;
}

export function HolidaysPage() {
    const [form, setForm] = useState<CreateHolidayRequestRequestDto>({
        accountType: "STATUTORY",
        startDate: "",
        endDate: "",
        comment: ""
    });

    const [preview, setPreview] =
        useState<HolidayFundingPreviewDto | null>(null);

    const [requests, setRequests] = useState<HolidayRequestDto[]>([]);
    const [isLoadingRequests, setIsLoadingRequests] = useState(true);
    const [requestsError, setRequestsError] = useState(false);
    const [isSubmitting, setIsSubmitting] = useState(false);

    const [isLoading, setIsLoading] = useState(false);

    // Denmark-local date, matching the backend.
    const today = new Intl.DateTimeFormat("sv-SE", {
        timeZone: "Europe/Copenhagen",
        year: "numeric",
        month: "2-digit",
        day: "2-digit"
    }).format(new Date());

    // Rolling three-year limit.
    const maxYear = Number(today.slice(0, 4)) + 3;
    const month = Number(today.slice(5, 7));
    const day = Number(today.slice(8, 10));

    const maxDay = Math.min(
        day,
        new Date(Date.UTC(maxYear, month, 0)).getUTCDate()
    );

    const maxDate =
        `${maxYear}-${today.slice(5, 7)}-${String(maxDay).padStart(2, "0")}`;

    function updateForm(changes: Partial<CreateHolidayRequestRequestDto>) {
        setForm(current => ({...current, ...changes}));

        // Previously calculated previews are no longer valid.
        setPreview(null);
    }

    async function handlePreview(event: FormEvent<HTMLFormElement>) {
        event.preventDefault();

        if (!form.startDate || !form.endDate ||
            form.endDate < form.startDate) {
            toast.error("Please select a valid date range");
            return;
        }

        setIsLoading(true);
        setPreview(null);

        try {
            const response = await api.api.holidayRequestPreviewFunding({
                ...form,
                comment: form.comment?.trim() || null
            });

            setPreview(response.data);

        } catch (error) {
            const message = error instanceof Response
                ? (error as Response & {
                    error?: { title?: string }
                }).error?.title
                : null;

            toast.error(message || "Unable to preview holiday request.");
            console.error(error);

        } finally {
            setIsLoading(false);
        }
    }

    async function handleSubmitRequest() {
        if (!preview || isSubmitting) return;

        setIsSubmitting(true);

        try {
            await api.api.holidayRequestSubmitRequest({
                ...form,
                comment: form.comment?.trim() || null
            });

            toast.success("Holiday request submitted for approval.");

            setPreview(null);
            setForm(current => ({
                ...current,
                startDate: "",
                endDate: "",
                comment: ""
            }));

            void loadRequests();

        } catch (error) {
            const message = error instanceof Response
                ? (error as Response & {
                    error?: { title?: string }
                }).error?.title
                : null;

            toast.error(message || "Unable to submit holiday request.");
            console.error(error);

        } finally {
            setIsSubmitting(false);
        }
    }

    async function loadRequests() {
        setIsLoadingRequests(true);
        setRequestsError(false);

        try {
            const response = await api.api.holidayRequestGetMyRequests();
            setRequests(response.data);
        } catch (error) {
            console.error(error);
            setRequestsError(true);
        } finally {
            setIsLoadingRequests(false);
        }
    }

    useEffect(() => {
        void loadRequests();
    }, []);

    return (
        <section className="panel">
            <div className="section-heading">
                <div>
                    <h2>Request holiday</h2>
                    <p>
                        Select your holiday period and preview
                        the deduction before submitting.
                    </p>
                </div>
            </div>

            <form onSubmit={handlePreview}>
                <div className="card-grid">
                    <div className="form-field">
                        <label htmlFor="account-type">
                            Holiday account
                        </label>

                        <select
                            id="account-type"
                            value={form.accountType}
                            disabled={isLoading || isSubmitting}
                            onChange={event => updateForm({
                                accountType: event.target.value
                            })}
                        >
                            <option value="STATUTORY">
                                Statutory holiday (Weeks 1–5)
                            </option>

                            <option value="SIXTH_WEEK">
                                Sixth week (if applicable)
                            </option>
                        </select>
                    </div>

                    <div />

                    <div className="form-field">
                        <label htmlFor="start-date">
                            Start date
                        </label>

                        <input
                            id="start-date"
                            type="date"
                            min={today}
                            max={maxDate}
                            value={form.startDate}
                            disabled={isLoading || isSubmitting}
                            onChange={event => updateForm({
                                startDate: event.target.value
                            })}
                            required
                        />
                    </div>

                    <div className="form-field">
                        <label htmlFor="end-date">
                            End date
                        </label>

                        <input
                            id="end-date"
                            type="date"
                            min={form.startDate || today}
                            max={maxDate}
                            value={form.endDate}
                            disabled={isLoading || isSubmitting}
                            onChange={event => updateForm({
                                endDate: event.target.value
                            })}
                            required
                        />
                    </div>
                </div>

                <div className="form-field">
                    <label htmlFor="comment">
                        Comment (optional)
                    </label>

                    <textarea
                        id="comment"
                        value={form.comment ?? ""}
                        disabled={isLoading || isSubmitting}
                        onChange={event => updateForm({
                            comment: event.target.value
                        })}
                        placeholder="Additional information..."
                    />
                </div>

                <div className="form-actions">
                    <button
                        type="submit"
                        disabled={isLoading || isSubmitting}
                    >
                        {isLoading
                            ? "Calculating..."
                            : "Preview holiday"}
                    </button>
                </div>
            </form>

            {preview && (
                <>
                    <hr />

                    <div className="section-heading">
                        <div>
                            <h2>Holiday preview</h2>
                            <p>
                                Calculated using your working schedule
                                and applicable holiday rules.
                            </p>
                        </div>
                    </div>

                    <div className="table-wrapper">
                        <table>
                            <tbody>
                            <tr>
                                <th scope="row">Working days</th>
                                <td>
                                    {preview.deduction?.workingDays ?? 0}
                                </td>
                            </tr>

                            <tr>
                                <th scope="row">Requested hours</th>
                                <td>
                                    {formatHours(
                                        preview.deduction?.totalHours
                                    )}
                                </td>
                            </tr>

                            <tr>
                                <th scope="row">
                                    Balance after request
                                </th>
                                <td>
                                    <strong>
                                        {formatHours(
                                            preview.balanceAfterRequestHours
                                        )}
                                    </strong>
                                </td>
                            </tr>
                            </tbody>
                        </table>
                    </div>

                    {preview.requiresDebt ? (
                        <>
                            <p className="status status-pending">
                                Requires Accountant debt authorization
                            </p>

                            <div className="table-wrapper">
                                <table>
                                    <tbody>
                                    <tr>
                                        <th scope="row">
                                            Maximum projected debt
                                        </th>
                                        <td>
                                            {formatHours(
                                                preview.peakDebtHours
                                            )}
                                        </td>
                                    </tr>

                                    <tr>
                                        <th scope="row">
                                            Permitted debt
                                        </th>
                                        <td>
                                            {formatHours(
                                                preview.debtLimitHours
                                            )}
                                        </td>
                                    </tr>
                                    </tbody>
                                </table>
                            </div>
                        </>
                    ) : (
                        <p className="status status-approved">
                            No debt authorization required
                        </p>
                    )}

                    {preview.recoveries?.map(recovery => (
                        <p
                            key={recovery.recoveryDeadline}
                            className="muted"
                        >
                            Expected recovery by{" "}
                            {recovery.recoveryDeadline}:{" "}
                            {formatHours(
                                recovery.projectedBalanceHours
                            )}
                        </p>
                    ))}

                    <div className="section-heading">
                        <div>
                            <h2>Deducted working days</h2>
                            <p>
                                Weekends and public/company holidays
                                are excluded.
                            </p>
                        </div>
                    </div>

                    <div className="table-wrapper">
                        <table>
                            <thead>
                            <tr>
                                <th>Date</th>
                                <th>Hours</th>
                            </tr>
                            </thead>

                            <tbody>
                            {preview.deduction?.days?.map(day => (
                                <tr key={day.date}>
                                    <td>{day.date}</td>
                                    <td>
                                        {formatHours(day.hours)}
                                    </td>
                                </tr>
                            ))}
                            </tbody>
                        </table>
                        <div className="form-actions">
                            <button
                                type="button"
                                onClick={handleSubmitRequest}
                                disabled={isLoading || isSubmitting}
                            >
                                {isSubmitting
                                    ? "Submitting..."
                                    : "Submit holiday request"}
                            </button>
                        </div>
                    </div>
                </>
            )}
            <hr />

            <div className="section-heading">
                <div>
                    <h2>My holiday requests</h2>
                    <p>View your submitted requests and their statuses.</p>
                </div>

                <button
                    type="button"
                    className="button secondary"
                    onClick={() => void loadRequests()}
                    disabled={isLoadingRequests}
                >
                    Refresh
                </button>
            </div>

            {isLoadingRequests && (
                <p className="loading-state">
                    Loading holiday requests...
                </p>
            )}

            {requestsError && (
                <p role="alert" className="status status-rejected">
                    Unable to load your holiday requests.
                </p>
            )}

            {!isLoadingRequests && !requestsError && requests.length === 0 && (
                <p className="empty-state">
                    You haven't submitted any holiday requests yet.
                </p>
            )}

            {!isLoadingRequests && !requestsError && requests.length > 0 && (
                <div className="table-wrapper">
                    <table>
                        <thead>
                        <tr>
                            <th>Period</th>
                            <th>Account</th>
                            <th>Hours</th>
                            <th>Status</th>
                            <th>Review comment</th>
                        </tr>
                        </thead>

                        <tbody>
                        {requests.map(request => (
                            <tr key={request.holidayRequestId}>
                                <td>
                                    {request.startDate} – {request.endDate}
                                </td>

                                <td>
                                    {request.accountType === "STATUTORY"
                                        ? "Statutory"
                                        : "Sixth week"}
                                </td>

                                <td>
                                    {formatHours(request.requestedHours)}
                                </td>

                                <td>
                            <span
                                className={`status status-${request.status?.toLowerCase()}`}
                            >
                                {request.status}
                            </span>
                                </td>

                                <td>
                                    {request.reviewComment || "—"}
                                </td>
                            </tr>
                        ))}
                        </tbody>
                    </table>
                </div>
            )}

            <HolidayCancellations
                requests={requests}
                today={today}
            />

            <HolidayTransfers />
        </section>
    );
}