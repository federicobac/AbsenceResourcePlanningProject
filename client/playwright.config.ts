import { defineConfig, devices } from "@playwright/test";
import { randomUUID } from "node:crypto";
import { tmpdir } from "node:os";
import { dirname, join, resolve } from "node:path";
import { fileURLToPath } from "node:url";

const clientDir = dirname(fileURLToPath(import.meta.url));
const apiDir = resolve(clientDir, "../server/API");
const dbPath = join(tmpdir(), `arp-e2e-${randomUUID()}.db`);

export default defineConfig({
    testDir: "./e2e",
    fullyParallel: false,
    workers: 1,
    retries: 0,
    reporter: process.env.CI ? "github" : "list",
    use: {
        baseURL: "http://localhost:3000",
        trace: "retain-on-failure",
        screenshot: "only-on-failure"
    },
    projects: [
        { name: "chromium", use: { ...devices["Desktop Chrome"] } }
    ],
    webServer: [
        {
            name: "API (E2E)",
            command: "dotnet run --no-launch-profile --urls http://localhost:5000",
            cwd: apiDir,
            url: "http://localhost:5000/api/User/me", // 401 means API is ready
            timeout: 120_000,
            reuseExistingServer: false,
            env: {
                ...process.env,
                ASPNETCORE_ENVIRONMENT: "E2E",
                ConnectionStrings__Default: `Data Source=${dbPath};Pooling=False`
            }
        },
        {
            name: "React frontend",
            command: "bun dev",
            cwd: clientDir,
            url: "http://localhost:3000/login",
            timeout: 60_000,
            reuseExistingServer: false
        }
    ]
});
