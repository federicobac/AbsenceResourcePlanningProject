import { expect, test, type Page } from "@playwright/test";

function futureTuesday() {
    const today = new Intl.DateTimeFormat("sv-SE", {
        timeZone: "Europe/Copenhagen",
        year: "numeric",
        month: "2-digit",
        day: "2-digit"
    }).format(new Date());

    const date = new Date(`${today}T00:00:00Z`);
    date.setUTCDate(date.getUTCDate() + 70);

    // Different date from employee-holiday.spec.ts (+42 days).
    while (date.getUTCDay() !== 2 || date.toISOString().slice(5, 10) === "01-01") {
        date.setUTCDate(date.getUTCDate() + 1);
    }

    return date.toISOString().slice(0, 10);
}

async function signIn(page: Page, username: string, password: string) {
    await page.goto("/login");
    await page.getByLabel("Username").fill(username);
    await page.getByLabel("Password").fill(password);
    await page.getByRole("button", { name: "Sign in" }).click();
}

test("Accountant can approve an employee holiday request", async ({ page }) => {
    const date = futureTuesday();
    const requestComment = "E2E approval workflow";
    const reviewComment = "Approved by Playwright";

    // Arrange: create a pending request through the Employee UI.
    await signIn(page, "employee", "E2EEmployee123!");
    await page.getByRole("navigation", { name: "Main navigation" })
        .getByRole("link", { name: "Requests", exact: true }).click();

    await page.getByLabel("Holiday account", { exact: true }).selectOption("STATUTORY");
    await page.getByLabel("Start date").fill(date);
    await page.getByLabel("End date").fill(date);
    await page.getByLabel("Comment (optional)", { exact: true }).fill(requestComment);
    await page.getByRole("button", { name: "Preview holiday" }).click();
    await expect(page.getByRole("heading", { name: "Holiday preview" })).toBeVisible();
    await page.getByRole("button", { name: "Submit holiday request" }).click();

    const employeeRow = page.getByRole("row").filter({ hasText: `${date} – ${date}` });
    await expect(employeeRow).toContainText("Pending");

    // Act: review the same request as Accountant.
    await page.getByRole("button", { name: "Log out" }).click();
    await signIn(page, "accountant", "E2EAccountant123!");
    await page.getByRole("navigation", { name: "Main navigation" })
        .getByRole("link", { name: "Accountant", exact: true }).click();

    const pendingRow = page.getByRole("row")
        .filter({ hasText: `${date} – ${date}` })
        .filter({ hasText: requestComment });

    await expect(pendingRow).toBeVisible();
    await pendingRow.getByRole("button", { name: "Review", exact: true }).click();
    await expect(page.getByRole("heading", { name: "Review holiday request" })).toBeVisible();
    await expect(page.getByRole("row").filter({ hasText: "Debt required" })).toContainText("No");

    await page.getByLabel("Review comment (optional)", { exact: true }).fill(reviewComment);
    await page.getByRole("button", { name: "Approve holiday" }).click();
    await expect(pendingRow).toHaveCount(0);

    // Assert: the Employee sees the persisted Approved status.
    await page.getByRole("button", { name: "Log out" }).click();
    await signIn(page, "employee", "E2EEmployee123!");
    await page.getByRole("navigation", { name: "Main navigation" })
        .getByRole("link", { name: "Requests", exact: true }).click();

    const approvedRow = page.getByRole("row").filter({ hasText: `${date} – ${date}` });
    await expect(approvedRow).toContainText("Approved");
    await expect(approvedRow).toContainText(reviewComment);
});
