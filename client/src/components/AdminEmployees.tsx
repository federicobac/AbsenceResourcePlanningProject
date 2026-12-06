import { useEffect, useState, type FormEvent } from "react";
import toast from "react-hot-toast";
import type { CreateWorkingScheduleRequestDto, HolidayAccountEntryDto, UserDto } from "../../Api.ts";
import { api } from "@/apiClient.ts";
import { AdminWorkingSchedules } from "@/components/AdminWorkingSchedules.tsx";

const weekdays = [
    { key: "monday", label: "Monday" },
    { key: "tuesday", label: "Tuesday" },
    { key: "wednesday", label: "Wednesday" },
    { key: "thursday", label: "Thursday" },
    { key: "friday", label: "Friday" }
] as const;

type Weekday = typeof weekdays[number]["key"];
type DayHours = { from: string; to: string };

const emptySchedule: Record<Weekday, DayHours> = {
    monday: { from: "", to: "" },
    tuesday: { from: "", to: "" },
    wednesday: { from: "", to: "" },
    thursday: { from: "", to: "" },
    friday: { from: "", to: "" }
};

function apiTime(time: string) {
    return time ? `${time}:00` : null;
}

function accountTypeLabel(type?: string) {
    if (type === "STATUTORY") return "Statutory holiday (Weeks 1–5)";
    if (type === "SIXTH_WEEK") return "Sixth week";
    return type ?? "Unknown";
}

function latestCompletedMonthDenmark() {
    const currentMonth = new Intl.DateTimeFormat("sv-SE", {
        timeZone: "Europe/Copenhagen",
        year: "numeric",
        month: "2-digit"
    }).format(new Date());

    const year = Number(currentMonth.slice(0, 4));
    const month = Number(currentMonth.slice(5, 7));

    return month === 1
        ? `${year - 1}-12`
        : `${year}-${String(month - 1).padStart(2, "0")}`;
}

export function AdminEmployees() {
    const [users, setUsers] = useState<UserDto[]>([]);
    const [selectedEmployeeId, setSelectedEmployeeId] = useState<string | null>(null);
    const [loading, setLoading] = useState(true);
    const [error, setError] = useState(false);
    const [showCreateForm, setShowCreateForm] = useState(false);
    const [submitting, setSubmitting] = useState(false);

    const [username, setUsername] = useState("");
    const [email, setEmail] = useState("");
    const [password, setPassword] = useState("");
    const [validFrom, setValidFrom] = useState("");
    const [employmentType, setEmploymentType] = useState("FullTime");
    const [schedule, setSchedule] = useState(emptySchedule);

    const [editUsername, setEditUsername] = useState("");
    const [editEmail, setEditEmail] = useState("");
    const [editPassword, setEditPassword] = useState("");
    const [employeeAction, setEmployeeAction] = useState<"save" | "delete" | null>(null);

    const [accrualMonth, setAccrualMonth] = useState(latestCompletedMonthDenmark);
    const [accrualPosting, setAccrualPosting] = useState(false);
    const [accrualEntries, setAccrualEntries] = useState<HolidayAccountEntryDto[] | null>(null);
    const [accrualAccountTypes, setAccrualAccountTypes] = useState<Record<string, string>>({});

    const selectedEmployee = users.find(
        user => user.userId === selectedEmployeeId && user.role === "Employee"
    );

    async function loadUsers() {
        setLoading(true);
        setError(false);

        try {
            const response = await api.api.userGetUsers();
            setUsers(response.data);
        } catch (error) {
            console.error(error);
            setError(true);
        } finally {
            setLoading(false);
        }
    }

    useEffect(() => {
        void loadUsers();
    }, []);

    function selectEmployee(user: UserDto) {
        setSelectedEmployeeId(user.userId ?? null);
        setEditUsername(user.username ?? "");
        setEditEmail(user.email ?? "");
        setEditPassword("");
        setAccrualMonth(latestCompletedMonthDenmark());
        setAccrualEntries(null);
    }

    function closeEmployeeEditor() {
        setSelectedEmployeeId(null);
        setEditUsername("");
        setEditEmail("");
        setEditPassword("");
        setAccrualEntries(null);
    }

    async function handlePostAccrual(event: FormEvent<HTMLFormElement>) {
        event.preventDefault();
        if (!selectedEmployee?.userId || !accrualMonth || accrualPosting) return;

        if (accrualMonth > latestCompletedMonthDenmark()) {
            toast.error("Only completed months can be posted.");
            return;
        }

        if (!window.confirm(
            `Post monthly accrual for ${selectedEmployee.username} (${accrualMonth})?`
        )) return;

        setAccrualPosting(true);
        setAccrualEntries(null);
        setAccrualAccountTypes({});

        try {
            const response = await api.api.holidayAccountPostMonthlyAccrual(
                selectedEmployee.userId,
                `${accrualMonth}-01`
            );

            setAccrualEntries(response.data);
            toast.success(response.data.length > 0
                ? `${response.data.length} accrual entry/entries posted.`
                : "No new accrual entries were posted.");

            try {
                const accountsResponse = await api.api.holidayAccountGetEmployeeAccounts(
                    selectedEmployee.userId
                );
                const accountTypes: Record<string, string> = {};
                for (const account of accountsResponse.data) {
                    if (account.holidayAccountId && account.accountType) {
                        accountTypes[account.holidayAccountId] = account.accountType;
                    }
                }
                setAccrualAccountTypes(accountTypes);
            } catch (error) {
                console.error("Unable to load account types:", error);
            }
        } catch (error) {
            console.error(error);
            toast.error("Unable to post monthly accrual.");
        } finally {
            setAccrualPosting(false);
        }
    }

    async function handleUpdate(event: FormEvent<HTMLFormElement>) {
        event.preventDefault();
        if (!selectedEmployee?.userId) return;

        if (!editUsername.trim() ||
            !editEmail.trim().toLowerCase().endsWith("@businessesbjerg.com")) {
            toast.error("Enter a username and a valid organizational email.");
            return;
        }

        setEmployeeAction("save");
        try {
            await api.api.userUpdateUser(selectedEmployee.userId, {
                username: editUsername.trim(),
                email: editEmail.trim(),
                password: editPassword || null
            });

            toast.success("Employee updated successfully.");
            setEditPassword("");
            await loadUsers();
        } catch (error) {
            console.error(error);
            toast.error("Unable to update employee. Check for duplicate details.");
        } finally {
            setEmployeeAction(null);
        }
    }

    async function handleDelete() {
        if (!selectedEmployee?.userId) return;
        if (!window.confirm(`Delete ${selectedEmployee.username}? This cannot be undone.`)) {
            return;
        }

        setEmployeeAction("delete");
        try {
            await api.api.userDeleteUser(selectedEmployee.userId);
            toast.success("Employee deleted successfully.");
            closeEmployeeEditor();
            await loadUsers();
        } catch (error) {
            console.error(error);
            toast.error("Unable to delete employee. Holiday history or other records may prevent deletion.");
        } finally {
            setEmployeeAction(null);
        }
    }

    function updateTime(day: Weekday, field: "from" | "to", value: string) {
        setSchedule(current => ({
            ...current,
            [day]: { ...current[day], [field]: value }
        }));
    }

    function closeCreateForm() {
        setShowCreateForm(false);
        setUsername("");
        setEmail("");
        setPassword("");
        setValidFrom("");
        setEmploymentType("FullTime");
        setSchedule(emptySchedule);
    }

    async function handleCreate(event: FormEvent<HTMLFormElement>) {
        event.preventDefault();

        if (!email.trim().toLowerCase().endsWith("@businessesbjerg.com")) {
            toast.error("Email must belong to @businessesbjerg.com.");
            return;
        }

        if (weekdays.some(({ key }) => {
            const { from, to } = schedule[key];
            return Boolean(from) !== Boolean(to) || (Boolean(from) && to <= from);
        })) {
            toast.error("Provide both times for each working day, with the end after the start.");
            return;
        }

        if (!weekdays.some(({ key }) => schedule[key].from)) {
            toast.error("Enter working hours for at least one weekday.");
            return;
        }

        const workingSchedule: CreateWorkingScheduleRequestDto = {
            validFrom,
            validUntil: null,
            employmentType,
            mondayFrom: apiTime(schedule.monday.from),
            mondayTo: apiTime(schedule.monday.to),
            tuesdayFrom: apiTime(schedule.tuesday.from),
            tuesdayTo: apiTime(schedule.tuesday.to),
            wednesdayFrom: apiTime(schedule.wednesday.from),
            wednesdayTo: apiTime(schedule.wednesday.to),
            thursdayFrom: apiTime(schedule.thursday.from),
            thursdayTo: apiTime(schedule.thursday.to),
            fridayFrom: apiTime(schedule.friday.from),
            fridayTo: apiTime(schedule.friday.to)
        };

        setSubmitting(true);

        try {
            await api.api.userCreateUser({
                username: username.trim(),
                email: email.trim(),
                password,
                workingSchedule
            });

            toast.success("Employee created successfully.");
            closeCreateForm();
            await loadUsers();
        } catch (error) {
            console.error(error);
            toast.error("Unable to create employee. Check the details and schedule.");
        } finally {
            setSubmitting(false);
        }
    }

    return (
        <div>
            <div className="section-heading">
                <div>
                    <h2>Users</h2>
                    <p>View all accounts and select an employee to manage.</p>
                </div>
                <div className="form-actions" style={{ marginTop: 0 }}>
                    <button
                        type="button"
                        className="button"
                        onClick={() => setShowCreateForm(true)}
                        disabled={showCreateForm}
                    >
                        Add employee
                    </button>
                    <button
                        type="button"
                        className="button secondary"
                        onClick={() => void loadUsers()}
                        disabled={loading}
                    >
                        Refresh
                    </button>
                </div>
            </div>

            {showCreateForm && (
                <section className="card" aria-label="Create employee" style={{ marginBottom: 20 }}>
                    <div className="section-heading">
                        <div>
                            <h2>New employee</h2>
                            <p>Create an Employee account with its initial working schedule.</p>
                        </div>
                    </div>

                    <form onSubmit={event => void handleCreate(event)}>
                        <div className="card-grid">
                            <label className="field">
                                Username
                                <input required value={username}
                                       onChange={event => setUsername(event.target.value)} />
                            </label>
                            <label className="field">
                                Email
                                <input type="email" required placeholder="name@businessesbjerg.com"
                                       value={email} onChange={event => setEmail(event.target.value)} />
                            </label>
                            <label className="field">
                                Password
                                <input type="password" required autoComplete="new-password"
                                       value={password} onChange={event => setPassword(event.target.value)} />
                            </label>
                            <label className="field">
                                Schedule starts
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

                        <h3 style={{ marginTop: 24, marginBottom: 8 }}>Weekly working hours</h3>
                        <p className="muted" style={{ marginBottom: 12 }}>
                            Leave both times empty for a non-working weekday.
                        </p>

                        <div className="table-wrapper">
                            <table>
                                <thead>
                                <tr><th>Day</th><th>From</th><th>To</th></tr>
                                </thead>
                                <tbody>
                                {weekdays.map(({ key, label }) => (
                                    <tr key={key}>
                                        <th scope="row">{label}</th>
                                        <td>
                                            <input type="time" aria-label={`${label} start time`}
                                                   value={schedule[key].from}
                                                   onChange={event => updateTime(key, "from", event.target.value)} />
                                        </td>
                                        <td>
                                            <input type="time" aria-label={`${label} end time`}
                                                   value={schedule[key].to}
                                                   onChange={event => updateTime(key, "to", event.target.value)} />
                                        </td>
                                    </tr>
                                ))}
                                </tbody>
                            </table>
                        </div>

                        <div className="form-actions">
                            <button type="button" className="button secondary"
                                    onClick={closeCreateForm} disabled={submitting}>
                                Cancel
                            </button>
                            <button type="submit" className="button" disabled={submitting}>
                                {submitting ? "Creating..." : "Create employee"}
                            </button>
                        </div>
                    </form>
                </section>
            )}

            {loading && <p className="loading-state">Loading users...</p>}

            {!loading && error && (
                <p role="alert" className="status status-rejected">
                    Unable to load users.
                </p>
            )}

            {!loading && !error && users.length === 0 && (
                <p className="empty-state">No users found.</p>
            )}

            {!loading && !error && users.length > 0 && (
                <div className="table-wrapper">
                    <table>
                        <thead>
                        <tr>
                            <th>Username</th>
                            <th>Email</th>
                            <th>Role</th>
                            <th>Action</th>
                        </tr>
                        </thead>
                        <tbody>
                        {users.map(user => (
                            <tr key={user.userId}>
                                <td>{user.username}</td>
                                <td>{user.email}</td>
                                <td>{user.role}</td>
                                <td>
                                    {user.role === "Employee" && user.userId && (
                                        <button
                                            type="button"
                                            className="button secondary"
                                            aria-pressed={selectedEmployeeId === user.userId}
                                            disabled={accrualPosting}
                                            onClick={() => selectEmployee(user)}
                                        >
                                            {selectedEmployeeId === user.userId ? "Selected" : "Manage"}
                                        </button>
                                    )}
                                </td>
                            </tr>
                        ))}
                        </tbody>
                    </table>
                </div>
            )}

            {selectedEmployee && !error && (
                <>
                    <section className="card" aria-label="Edit employee" style={{ marginTop: 20 }}>
                        <div className="section-heading">
                            <div>
                                <h2>Manage {selectedEmployee.username}</h2>
                                <p>Edit employee details. Leave the password empty to keep it unchanged.</p>
                            </div>
                        </div>

                        <form onSubmit={event => void handleUpdate(event)}>
                            <div className="card-grid">
                                <label className="field">
                                    Username
                                    <input required value={editUsername}
                                           onChange={event => setEditUsername(event.target.value)} />
                                </label>
                                <label className="field">
                                    Email
                                    <input type="email" required value={editEmail}
                                           onChange={event => setEditEmail(event.target.value)} />
                                </label>
                                <label className="field">
                                    New password (optional)
                                    <input type="password" autoComplete="new-password" value={editPassword}
                                           onChange={event => setEditPassword(event.target.value)} />
                                </label>
                            </div>

                            <div className="form-actions">
                                <button type="button" className="button danger"
                                        disabled={employeeAction !== null || accrualPosting}
                                        onClick={() => void handleDelete()}>
                                    {employeeAction === "delete" ? "Deleting..." : "Delete employee"}
                                </button>
                                <button type="button" className="button secondary"
                                        disabled={employeeAction !== null || accrualPosting}
                                        onClick={closeEmployeeEditor}>
                                    Close
                                </button>
                                <button type="submit" className="button"
                                        disabled={employeeAction !== null}>
                                    {employeeAction === "save" ? "Saving..." : "Save changes"}
                                </button>
                            </div>
                        </form>
                    </section>
                    {selectedEmployee.userId && (
                        <AdminWorkingSchedules
                            key={selectedEmployee.userId}
                            employeeId={selectedEmployee.userId}
                        />
                    )}

                    <section className="card" aria-label="Monthly accrual" style={{ marginTop: 20 }}>
                        <div className="section-heading">
                            <div>
                                <h2>Monthly accrual</h2>
                                <p>Post holiday accrual for a completed month for {selectedEmployee.username}.</p>
                            </div>
                        </div>

                        <form onSubmit={event => void handlePostAccrual(event)}>
                            <div className="card-grid">
                                <label className="field">
                                    Accrual month
                                    <input
                                        type="month"
                                        required
                                        max={latestCompletedMonthDenmark()}
                                        value={accrualMonth}
                                        onChange={event => {
                                            setAccrualMonth(event.target.value);
                                            setAccrualEntries(null);
                                        }}
                                    />
                                </label>
                            </div>

                            <p className="muted">
                                This records accrual in the holiday-account ledger. Reposting a month
                                skips entries already recorded for that account and month.
                            </p>

                            <div className="form-actions">
                                <button
                                    type="submit"
                                    className="button"
                                    disabled={accrualPosting || employeeAction !== null || !accrualMonth}
                                >
                                    {accrualPosting ? "Posting..." : "Post monthly accrual"}
                                </button>
                            </div>
                        </form>

                        {accrualEntries !== null && (
                            accrualEntries.length === 0
                                ? <p className="empty-state">No new entries for this month.</p>
                                : (
                                    <div className="table-wrapper" style={{ marginTop: 16 }}>
                                        <table>
                                            <thead>
                                            <tr>
                                                <th>Effective date</th>
                                                <th>Account type</th>
                                                <th>Hours posted</th>
                                            </tr>
                                            </thead>
                                            <tbody>
                                            {accrualEntries.map(entry => (
                                                <tr key={entry.holidayAccountEntryId}>
                                                    <td>{entry.effectiveDate}</td>
                                                    <td>{accountTypeLabel(accrualAccountTypes[entry.holidayAccountId ?? ""])}</td>
                                                    <td>{(entry.hours ?? 0).toFixed(2)} h</td>
                                                </tr>
                                            ))}
                                            </tbody>
                                        </table>
                                    </div>
                                )
                        )}
                    </section>
                </>
            )}
        </div>
    );
}
