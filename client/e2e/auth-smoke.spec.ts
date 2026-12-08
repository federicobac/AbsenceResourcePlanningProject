import { expect, test } from "@playwright/test";

test("Employee and Accountant can log in and see their own workspace", async ({ page }) => {
    await page.goto("/login");

    await page.getByLabel("Username").fill("employee");
    await page.getByLabel("Password").fill("E2EEmployee123!");
    await page.getByRole("button", { name: "Sign in" }).click();

    await page.getByRole("link", { name: "Requests" }).click();
    await expect(page.getByRole("heading", { name: "Request holiday" })).toBeVisible();

    await page.getByRole("button", { name: "Log out" }).click();
    await expect(page).toHaveURL(/\/login$/);

    await page.getByLabel("Username").fill("accountant");
    await page.getByLabel("Password").fill("E2EAccountant123!");
    await page.getByRole("button", { name: "Sign in" }).click();

    await page.getByRole("link", { name: "Accountant" }).click();
    await expect(page.getByRole("heading", { name: "Pending approvals" })).toBeVisible();
});
