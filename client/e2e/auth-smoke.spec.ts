import { expect, test } from "@playwright/test";

test("Employee and Accountant can log in and see their own workspace", async ({ page }) => {
    await page.goto("/login");

    // Employee
    await page.getByLabel("Username").fill("employee");
    await page.getByLabel("Password").fill("E2EEmployee123!");
    await page.getByRole("button", { name: "Sign in" }).click();

    await page
        .getByRole("navigation", { name: "Main navigation" })
        .getByRole("link", { name: "Requests", exact: true })
        .click();

    await expect(
        page.getByRole("heading", { name: "Request holiday" })
    ).toBeVisible();

    // Logout
    await page.getByRole("button", { name: "Log out" }).click();
    await expect(page).toHaveURL(/\/login$/);

    // Accountant
    await page.getByLabel("Username").fill("accountant");
    await page.getByLabel("Password").fill("E2EAccountant123!");
    await page.getByRole("button", { name: "Sign in" }).click();

    await page
        .getByRole("navigation", { name: "Main navigation" })
        .getByRole("link", { name: "Accountant", exact: true })
        .click();

    await expect(
        page.getByRole("heading", { name: "Pending approvals" })
    ).toBeVisible();
});