import { useEffect, useState } from "react";

import type {
    SharedHolidayCalendarDto,
    EmployeeHolidayCalendarEntryDto,
    HolidayDateDto
} from "../../Api.ts";

import { api } from "@/apiClient.ts";

type Month = {
    year: number;
    month: number;
};

// Get today's date in Denmark.
function denmarkToday() {
    const parts = new Intl.DateTimeFormat("en-GB", {
        timeZone: "Europe/Copenhagen",
        year: "numeric",
        month: "2-digit",
        day: "2-digit"
    }).formatToParts(new Date());

    const part = (type: string) =>
        Number(parts.find(p => p.type === type)?.value);

    return {
        year: part("year"),
        month: part("month") - 1,
        day: part("day")
    };
}

function iso(year: number, month: number, day: number) {
    return `${year}-${String(month + 1).padStart(2, "0")}-${String(day).padStart(2, "0")}`;
}

function daysInMonth(year: number, month: number) {
    return new Date(Date.UTC(year, month + 1, 0)).getUTCDate();
}

function shiftMonth(value: Month, change: number): Month {
    const date = new Date(
        Date.UTC(value.year, value.month + change, 1)
    );

    return {
        year: date.getUTCFullYear(),
        month: date.getUTCMonth()
    };
}

function calendarDays(start: string, end: string) {
    return Math.round(
        (
            Date.parse(`${end}T00:00:00Z`) -
            Date.parse(`${start}T00:00:00Z`)
        ) / 86400000
    ) + 1;
}

export function SharedHolidayCalendar() {
    const today = denmarkToday();

    const [month, setMonth] = useState<Month>({
        year: today.year,
        month: today.month
    });

    const [calendar, setCalendar] =
        useState<SharedHolidayCalendarDto | null>(null);

    const [loading, setLoading] = useState(true);
    const [error, setError] = useState("");
    const [detail, setDetail] = useState("");

    // Same rolling three-year limit as our backend.
    const lastDay = Math.min(
        today.day,
        daysInMonth(today.year + 3, today.month)
    );

    const maxDate = iso(
        today.year + 3,
        today.month,
        lastDay
    );

    const firstDate = iso(month.year, month.month, 1);

    const endOfMonth = iso(
        month.year,
        month.month,
        daysInMonth(month.year, month.month)
    );

    const lastDate =
        endOfMonth < maxDate ? endOfMonth : maxDate;

    const nextMonth = shiftMonth(month, 1);

    const canGoForward =
        iso(nextMonth.year, nextMonth.month, 1) <= maxDate;

    const firstYear = Math.max(1, Math.min(today.year - 5, month.year));

    const years = Array.from(
        { length: today.year + 3 - firstYear + 1 },
        (_, index) => firstYear + index
    );

    // Retrieve the selected month's calendar.
    useEffect(() => {
        let cancelled = false;

        setLoading(true);
        setError("");
        setCalendar(null);
        setDetail("");

        api.api.holidayCalendarGetCalendar({
            startDate: firstDate,
            endDate: lastDate
        })
            .then(response => {
                if (!cancelled) {
                    setCalendar(response.data);
                }
            })
            .catch(error => {
                if (!cancelled) {
                    console.error(error);
                    setError(
                        "Unable to load the calendar. Please try again."
                    );
                }
            })
            .finally(() => {
                if (!cancelled) {
                    setLoading(false);
                }
            });

        return () => {
            cancelled = true;
        };
    }, [firstDate, lastDate]);

    // Group public and company holidays by date.
    const holidaysByDate = new Map<string, HolidayDateDto[]>();

    for (const holiday of calendar?.nonWorkingDays ?? []) {
        if (!holiday.date) continue;

        const existing = holidaysByDate.get(holiday.date) ?? [];

        existing.push(holiday);
        holidaysByDate.set(holiday.date, existing);
    }

    // Group approved holiday periods by employee.
    const employees = new Map<string, {
        username: string;
        holidays: EmployeeHolidayCalendarEntryDto[];
    }>();

    for (const holiday of calendar?.approvedHolidays ?? []) {
        if (!holiday.startDate || !holiday.endDate) continue;

        const key =
            holiday.userId ?? holiday.username ?? "Unknown";

        const entry = employees.get(key) ?? {
            username: holiday.username ?? "Unknown employee",
            holidays: []
        };

        entry.holidays.push(holiday);
        employees.set(key, entry);
    }

    const sortedEmployees = [...employees.entries()].sort(
        (a, b) => a[1].username.localeCompare(b[1].username)
    );

    const days = Array.from(
        { length: daysInMonth(month.year, month.month) },
        (_, i) => i + 1
    );

    const columns = `repeat(${days.length}, minmax(0, 1fr))`;

    function dayClass(day: number) {
        const date = iso(month.year, month.month, day);

        const holidays = holidaysByDate.get(date) ?? [];

        const weekDay = new Date(
            Date.UTC(month.year, month.month, day)
        ).getUTCDay();

        const kind =
            date > maxDate ? "is-outside"
                : holidays.some(h => h.type === "Public") ? "is-public"
                    : holidays.some(h => h.type === "Company") ? "is-company"
                        : weekDay === 0 || weekDay === 6 ? "is-weekend"
                            : "";

        const isToday =
            date === iso(today.year, today.month, today.day);

        return `cal-day ${kind} ${isToday ? "is-today" : ""}`;
    }

    const monthLabel = new Intl.DateTimeFormat("en-GB", {
        month: "long",
        timeZone: "UTC"
    }).format(new Date(Date.UTC(month.year, month.month, 1)));

    const shortMonth = new Intl.DateTimeFormat("en-GB", {
        month: "short",
        timeZone: "UTC"
    }).format(new Date(Date.UTC(month.year, month.month, 1)));

    return (
        <section
            className="panel calendar-panel"
            aria-labelledby="team-calendar-title"
        >
            <div className="cal-toolbar">
                <div>
                    <p className="eyebrow">Team availability</p>
                    <h2 id="team-calendar-title">
                        Shared holiday calendar
                    </h2>
                </div>

                <div className="cal-month-nav">
                    <button
                        type="button"
                        className="button secondary"
                        onClick={() => setMonth(shiftMonth(month, -1))}
                        aria-label="Previous month"
                    >
                        ‹
                    </button>

                    <strong>{monthLabel}</strong>

                    <select
                        aria-label="Select year"
                        value={month.year}
                        onChange={event => {
                            const year = Number(event.target.value);

                            setMonth({
                                year,
                                month: year === today.year + 3
                                    ? Math.min(month.month, today.month)
                                    : month.month
                            });
                        }}
                        style={{ width: "auto" }}
                    >
                        {years.map(year => (
                            <option key={year} value={year}>
                                {year}
                            </option>
                        ))}
                    </select>

                    <button
                        type="button"
                        className="button secondary"
                        onClick={() => setMonth(nextMonth)}
                        disabled={!canGoForward}
                        aria-label="Next month"
                    >
                        ›
                    </button>
                </div>
            </div>

            <div className="cal-legend">
                <span>
                    <i className="cal-key approved" />
                    Approved leave
                </span>

                <span>
                    <i className="cal-key public" />
                    Public holiday
                </span>

                <span>
                    <i className="cal-key company" />
                    Company holiday
                </span>

                <span>
                    <i className="cal-key weekend" />
                    Weekend
                </span>
            </div>

            {loading && (
                <p className="loading-state">
                    Loading calendar...
                </p>
            )}

            {error && (
                <p role="alert" className="cal-error">
                    {error}
                </p>
            )}

            {!loading && !error && calendar && (
                <>
                    <div className="cal-scroll">
                        <div className="cal-table">
                            {/* Calendar dates */}
                            <div className="cal-axis">
                                <div className="cal-name-label">
                                    Employee
                                </div>

                                <div
                                    className="cal-track"
                                    style={{
                                        gridTemplateColumns: columns
                                    }}
                                >
                                    {days.map(day => {
                                        const date = iso(
                                            month.year,
                                            month.month,
                                            day
                                        );

                                        const holidays =
                                            holidaysByDate.get(date) ?? [];

                                        const weekday = new Date(
                                            Date.UTC(
                                                month.year,
                                                month.month,
                                                day
                                            )
                                        ).getUTCDay();

                                        const label =
                                            day === 1 || weekday === 1
                                                ? `${day} ${shortMonth}`
                                                : "";

                                        const details = holidays
                                            .map(h =>
                                                `${h.type}: ${h.name}`
                                            )
                                            .join("; ");

                                        return (
                                            <div
                                                key={date}
                                                className={dayClass(day)}
                                                style={{
                                                    gridColumn:
                                                        `${day} / ${day + 1}`,
                                                    gridRow: 1
                                                }}
                                                title={
                                                    `${date}${details
                                                        ? ` — ${details}`
                                                        : ""}`
                                                }
                                            >
                                                {holidays.length > 0 ? (
                                                    <button
                                                        type="button"
                                                        className="cal-day-button"
                                                        onClick={() =>
                                                            setDetail(
                                                                `${date}: ${details}`
                                                            )
                                                        }
                                                        aria-label={
                                                            `${date}: ${details}`
                                                        }
                                                    >
                                                        <span>{label}</span>
                                                        <span className="cal-dot" />
                                                    </button>
                                                ) : (
                                                    <span className="cal-day-label">
                                                        {label}
                                                    </span>
                                                )}
                                            </div>
                                        );
                                    })}
                                </div>
                            </div>

                            {/* Employee rows */}
                            {sortedEmployees.map(([key, employee]) => (
                                <div className="cal-row" key={key}>
                                    <div className="cal-employee">
                                        {employee.username}
                                    </div>

                                    <div
                                        className="cal-track"
                                        style={{
                                            gridTemplateColumns: columns
                                        }}
                                    >
                                        {days.map(day => (
                                            <div
                                                key={day}
                                                className={dayClass(day)}
                                                style={{
                                                    gridColumn:
                                                        `${day} / ${day + 1}`,
                                                    gridRow: 1
                                                }}
                                            />
                                        ))}

                                        {employee.holidays.map(
                                            (holiday, index) => {
                                                const start =
                                                    holiday.startDate!;

                                                const end =
                                                    holiday.endDate!;

                                                // Clip periods to visible dates.
                                                const visibleStart =
                                                    start < firstDate
                                                        ? firstDate
                                                        : start;

                                                const visibleEnd =
                                                    end > lastDate
                                                        ? lastDate
                                                        : end;

                                                if (visibleEnd < visibleStart)
                                                    return null;

                                                const startCol = Number(
                                                    visibleStart.slice(-2)
                                                );

                                                const endCol =
                                                    Number(
                                                        visibleEnd.slice(-2)
                                                    ) + 1;

                                                const total =
                                                    calendarDays(start, end);

                                                return (
                                                    <button
                                                        type="button"
                                                        className="cal-range"
                                                        key={
                                                            `${start}-${end}-${index}`
                                                        }
                                                        style={{
                                                            gridColumn:
                                                                `${startCol} / ${endCol}`,
                                                            gridRow: 1
                                                        }}
                                                        title={
                                                            `${employee.username}: ` +
                                                            `${start} to ${end} ` +
                                                            `(${total} calendar days)`
                                                        }
                                                        aria-label={
                                                            `${employee.username}: ` +
                                                            `${start} to ${end} ` +
                                                            `(${total} calendar days)`
                                                        }
                                                        onClick={() =>
                                                            setDetail(
                                                                `${employee.username}: ` +
                                                                `${start} to ${end} ` +
                                                                `(${total} calendar days; ` +
                                                                `deducted hours are calculated separately).`
                                                            )
                                                        }
                                                    >
                                                        {total}d
                                                    </button>
                                                );
                                            }
                                        )}
                                    </div>
                                </div>
                            ))}

                            {sortedEmployees.length === 0 && (
                                <p className="cal-empty">
                                    No approved employee holidays this month.
                                </p>
                            )}
                        </div>
                    </div>

                    {detail && (
                        <p className="cal-detail" role="status">
                            {detail}
                        </p>
                    )}

                    <div className="cal-holiday-list">
                        {(calendar.nonWorkingDays ?? [])
                            .filter(h =>
                                h.type === "Public" ||
                                h.type === "Company"
                            )
                            .map(h => (
                                <span
                                    key={
                                        h.holidayDateId ??
                                        `${h.type}-${h.date}`
                                    }
                                >
                                    <strong>{h.date}</strong>
                                    {" · "}
                                    {h.name} ({h.type})
                                </span>
                            ))}
                    </div>
                </>
            )}
        </section>
    );
}