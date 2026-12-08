import { expect, test } from "@playwright/test";

function futureWorkingDay() {
    const today = new Intl.DateTimeFormat("sv-SE", {
        timeZone: "Europe/Copenhagen",
        year: "numeric",
        month: "2-digit",
        day: "2-digit"
    }).format(new Date());

    const date = new Date(`${today}T00:00:00Z`);
    date.setUTCDate(date.getUTCDate() + 42);

    // Tuesday matches the seeded employee's 7.5-hour schedule.
    // January 1 is the public holiday in our E2E test fixture.
    while (date.getUTCDay() !== 2 || date.toISOString().slice(5, 10) === "01-01") {
        date.setUTCDate(date.getUTCDate() + 1);
    }

    return date.toISOString().slice(0, 10);
}

test("Employee can preview and submit a holiday request", async ({ page }) => {
    const holidayDate = futureWorkingDay();

    await page.goto("/login");
    await page.getByLabel("Username").fill("employee");
    await page.getByLabel("Password").fill("E2EEmployee123!");
    await page.getByRole("button", { name: "Sign in" }).click();

    await page
        .getByRole("navigation", { name: "Main navigation" })
        .getByRole("link", { name: "Requests", exact: true })
        .click();

    await expect(page.getByRole("heading", { name: "Request holiday" })).toBeVisible();

    await page.getByLabel("Holiday account", { exact: true }).selectOption("STATUTORY");
    await page.getByLabel("Start date").fill(holidayDate);
    await page.getByLabel("End date").fill(holidayDate);
    await page.getByRole("button", { name: "Preview holiday" }).click();

    await expect(page.getByRole("heading", { name: "Holiday preview" })).toBeVisible();
    await expect(page.getByRole("row").filter({ hasText: "Working days" })).toContainText("1");
    await expect(page.getByRole("row").filter({ hasText: "Requested hours" })).toContainText("7.50 h");

    await page.getByRole("button", { name: "Submit holiday request" }).click();

    const requestRow = page.getByRole("row").filter({
        hasText: `${holidayDate} – ${holidayDate}`
    });
    await expect(requestRow).toBeVisible();
    await expect(requestRow).toContainText("Statutory");
    await expect(requestRow).toContainText("Pending");
});
