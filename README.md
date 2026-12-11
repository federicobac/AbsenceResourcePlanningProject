# Absence Resource Planning

A web application for managing employee holidays and absences at Business Esbjerg. Employees can request leave and check their balances, accountants handle approvals and absences, and administrators manage employees and company rules.

## Links

- **Repository:** [AbsenceResourcePlanningProject](https://github.com/federicobac/AbsenceResourcePlanningProject)
- **Deployed application:** [https://absenceresourceplanningproject-calm-snowflake-2777.fly.dev]
- **API/Swagger:** [https://absenceresourceplanningproject-calm-snowflake-2777.fly.dev/swagger]
- **Swagger:** Available also locally at `http://localhost:5000/swagger`
- **GitHub Project board:** [https://github.com/users/federicobac/projects/6]

## Current state

The project includes:

- Login with username/password and three separate roles: Employee, Accountant and Admin.
- Holiday balances, projections, requests, cancellations and transfers.
- Accountant approval of requests and registration of employee absences.
- Admin management of employees, working schedules, holiday rules and company days off.
- Automatic Danish public-holiday imports and holiday accrual processing.
- A shared holiday calendar and role-specific interfaces.

## Technology and structure

| Part | Technology / responsibility |
| --- | --- |
| `client/` | React, TypeScript, Bun; interface and Playwright tests |
| `server/API/` | ASP.NET Core (.NET 10); controllers, JWT and Swagger |
| `server/Service/` | Business logic, validation and DTOs |
| `server/Infra/` | LINQ to DB, entities and FluentMigrator migrations |
| `server/Tests/` | xUnit unit and integration tests |
| `.github/workflows/` | Automated tests and Fly.io deployment |

We keep business rules in the service layer, database access in infrastructure, and HTTP handling in controllers. DTOs separate API requests from database entities. Development uses SQLite; the deployed configuration uses PostgreSQL. In Production, ASP.NET Core also serves the built React app.

### Program.cs Refactoring and Dependency Injection

As the project grew, `Program.cs` became cluttered with service registrations and configuration. We refactored it by moving these responsibilities into extension classes.

We introduced `ServiceCollectionExtensions.cs` in the Service layer to centralize dependency injection for application services, security, and utilities. We also separated database configuration, migrations, JWT authentication, and Swagger setup into extension classes within `API/Extensions/`.

This allows us to register services through simple calls such as:

```csharp
builder.Services.AddServiceLayer(jwtSettings);
```

The refactoring keeps `Program.cs` focused on application startup and middleware configuration, making the code easier to read, maintain, and extend without changing its functionality.

## Security and authorization

The API uses JWT authentication, Argon2 password hashing and server-side role checks. Employee emails must use `@businessesbjerg.com`. Roles are **separate, not hierarchical**: an Admin does not automatically have Accountant permissions.

| Action | Employee | Accountant | Admin |
| --- | :---: | :---: | :---: |
| View shared calendar and holidays | Yes | Yes | Yes |
| View own account information | Yes | Yes | Yes |
| Check own holiday balance and submit requests | Yes | No | No |
| Request holiday cancellations and transfers | Yes | No | No |
| Review and approve/reject requests | No | Yes | No |
| Register and view employee absences | No | Yes | No |
| View other employees' holiday accounts | No | Yes | Yes |
| View employee directory for accounting | No | Yes | No |
| Create, edit and delete employee accounts | No | No | Yes |
| Manage schedules, company holidays and rule settings | No | No | Yes |

Login is public; the other listed operations require authentication. Employee actions use the identity in the JWT, not a user ID supplied by the frontend. The frontend hides unauthorized pages, but **the backend enforces access**.

Production uses HTTPS. Database credentials, JWT keys and seeded account passwords must be supplied through environment variables/secrets, not committed to Git.

## Running locally

Requires Docker for the full app, or .NET 10 and Bun for separate development servers.

For Docker, copy `.env.example` to `.env`, replace the example values, then run from the repository root:

```bash
docker compose up -d db
docker compose run --build --rm api --migrate=true
docker compose up --build -d
```

Open `http://localhost:8080`. Stop with `docker compose down`.

For separate development servers, configure a local `Jwt__Key`, then run:

```bash
# Terminal 1, from server/API
dotnet run --launch-profile http

# Terminal 2, from client
bun install --frozen-lockfile
bun dev
```

The development client runs at `http://localhost:3000`, with the API at `http://localhost:5000`.

## Testing and CI/CD


We mainly followed **Test Last (TL)**: features were implemented first and then checked with manual and automated tests.

We used **Swagger for manual API testing** throughout development. After implementing endpoints, we tested requests and responses,
checked validation errors, and verified authentication and role-based permissions using JWT tokens.
This helped us identify and fix issues before moving on to automated testing and knowledge/insight on how to structure such tests.

For CI/CD we used three test levels:

| Level | Tools | Examples |
| --- | --- | --- |
| Unit | xUnit | Date validation and holiday-account types |
| Integration | xUnit, isolated SQLite database | Authentication, authorization, accrual, working schedules and holiday approvals |
| End-to-end | Playwright | Login, employee holiday request and accountant approval through the browser |

For example, `EmployeeRequest_AccountantApproval_UpdatesStatusAndLedger` checks that approving a holiday updates both its status and account entries. The Playwright accountant-approval test checks the same workflow through the interface. Integration tests use temporary databases and mocked public-holiday API responses.

```bash
# From repository root
dotnet test server/Tests/Tests.csproj

# From client
bun run test:e2e
```

GitHub Actions runs backend and Playwright tests on pushes and pull requests to `main`/`master`. A separate workflow deploys to Fly.io on pushes to those branches.

**CI evidence:** [https://github.com/federicobac/AbsenceResourcePlanningProject/pull/174]

## Teamwork and GitHub Project

We used GitHub branches (`harold`, `federico` and `master`), issues and a project board to organize the work.

- **Teamwork implementation:** Peer-Cooding, review of code happened simultaneously and milestones were checked together. This way of working improved code quality (real-time review catched bugs early and led to cleaner overall project design), sped up team learning (shared context and project overview prevents single points of failure and speeds up the knowledge-sharing process), and reduces knowledge silos (working together on defining the desing as well as on the implementation of the project features).
- **Pull request / code review example:** https://github.com/federicobac/AbsenceResourcePlanningProject/pull/175 This example showed how the created pull request was blocking the CI tests because of a bug found (the login requests was not successfull because of incorrect URL): once the bug was fixed, the pull request showed successfully passed CI tests, allowing us to merge and close the PR.
- **What worked / what we would change:** Both team-members had up-to-date overview of the project status, each of us reached their desired learning milestones. Peer coding improved code quality, sped up onboarding, and eliminated knowledge silos through real-time collaboration. However, it also reduced short-term feature output by putting two developers on one task, making the development of the single features more time consuming.

**Project board progression**

The project has been splitted in 3 phases: phase 1 (project foundation and set-up; independent from phase 2), phase 2 (actual Business Esbjerg's project requirements and logic, frontend implementation, refactoring, testing and github actions) and phase 3 (database migration, deployment and README file).

- **Halfway:**

  The following screenshot represent the project status on the 07/12/2026, when we were implementing phase 2:
  <img width="1008" height="568" alt="image" src="https://github.com/user-attachments/assets/0bfd9e6b-d48d-49f8-b556-6099230000ca" />
  
- **Final:**

  Project status after phase 3 of the project on 11/12/2026:
  <img width="1366" height="768" alt="image" src="https://github.com/user-attachments/assets/03224c82-9ebe-4512-a59f-caba8e29bafe" />

  Open issues (See final section "Further development" for future work plans for improvements):
  <img width="1365" height="449" alt="image" src="https://github.com/user-attachments/assets/8ec63d78-710a-447c-ad88-cf1eb5f3a5fc" />


## Sustainability

**Lighthouse:**

- **Before:**

  <img width="1008" height="568" alt="image" src="https://github.com/user-attachments/assets/4bbdfe5f-7104-4d5a-bcf2-abb70386e7f9" />


- **After:**

  <img width="1920" height="1091" alt="lighthouse" src="https://github.com/user-attachments/assets/4592c4a0-c020-47c9-b0bb-12d733294d32" />

- **Change made:**
  After the deployment phase, we realize that the overall Lighthouse score of our deployment application was good. However, we decided to implement some features to improve the user experience.
  As documented by our pull request [https://github.com/federicobac/AbsenceResourcePlanningProject/pull/176], we decided to implement two feature within the Admin page/Administration section: pagination and a navigation bar that allow the Admin to search for users. The implementation of the feature was done to provide a better UX/UI for the admin, and attemped to reach a better overall Lighthouse score. In fact, adding pagination and a search significantly boosted our Lighthouse Performance score, primarily by reducing the initial payload size, DOM size, and main-thread JavaScript work.

## AI disclosure

| Purpose | How we used it |
| --- | --- |
| Brainstorming | Discussing architecture, workflows and possible solutions |
| Design | Figma AI was used to design the prototype for the system application |
| Feedback | Reviewing code, explaining errors and suggesting improvements or tests |
| Code generation | Producing code suggestions and snippets that we adapted during development, including commands/CLI commands |
| AI-generated files | `index.css`, `SharedHolidayCalendar.ts`, majority of return statement within `AccountantPage.tsx`, `TestWebApplicationFactory.cs` used to set the other tests, `github/workflows/tests.yml`, `github/workflows/fly-deploy.yml`, `Infra/Migrations/EnsureAccrualPostingMonth`, `Infra/Migrations/InitialSchema`, `Infra/Migrations/StructuralConstraints`, `API/Extensions/DatabaseExtensions`, `API/Extensions/DatabaseMigrationExtensions` |

**Disclaimer**: during the project we remained responsible for understanding and checking AI suggestions against our requirements and tests, including the AI-generated files.

## Further development

- **Employee Deactivation (Soft Delete)**: The current deletion functionality prevents removing employees with holiday records, as their history must be preserved for accounting purposes.
A better approach would be to introduce an **Active/Inactive status** instead of permanent deletion. This would require updating the user CRUD operations,frontend, and accrual logic.
We would also introduce a new ledger entry type to track inactive periods, during which employees accrue **0 hours**. When reactivated, a new accrual period would begin using the applicable rules, preventing retroactive accrual for inactive periods.
New employees would be active by default. Inactive employees would be hidden from the UI by default but remain accessible through search or filtering, preserving their records and accounting history.

**Known limitation:** Employee deletion is currently blocked when holiday-account history exists. We want to replace deletion with deactivation so accounting records remain accessible; this is planned work, not an implemented feature.

- Make deployment depend on successful automated tests. **Deployment is not currently dependent on a passing test workflow.**
- Expand test coverage for unusual holiday and authorization cases.
