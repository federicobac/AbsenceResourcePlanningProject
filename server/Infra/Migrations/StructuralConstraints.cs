using FluentMigrator;

namespace Infra.Migrations;

[Migration(202612090002)]
public sealed class StructuralConstraints : Migration
{
    public override void Up()
    {
        // Applies to new databases and existing, complete SQLite schemas.
        // If existing data violates one of these indexes, migration stops.
        Execute.Sql("""CREATE UNIQUE INDEX "UX_User_Username" ON "User" ("Username")""");
        Execute.Sql("""CREATE UNIQUE INDEX "UX_User_Email" ON "User" (LOWER("Email"))""");
        Execute.Sql("""CREATE UNIQUE INDEX "UX_User_SingletonRoles" ON "User" ("Role") WHERE "Role" IN ('Admin', 'Accountant')""");
        Execute.Sql("""CREATE UNIQUE INDEX "UX_WorkingSchedule_UserStart" ON "WorkingSchedule" ("UserId", "ValidFrom")""");
        Execute.Sql("""CREATE UNIQUE INDEX "UX_HolidayAccount_Period" ON "HolidayAccount" ("UserId", "AccountType", "EarningPeriodStart")""");
        Execute.Sql("""CREATE UNIQUE INDEX "UX_HolidayDate_TypeDate" ON "HolidayDate" ("Type", "Date")""");
        Execute.Sql("""CREATE UNIQUE INDEX "UX_GlobalRuleSet_Start" ON "GlobalRuleSet" ("ValidFrom")""");
        Execute.Sql("""CREATE UNIQUE INDEX "UX_RulePresetPeriod_Start" ON "RulePresetPeriod" ("ValidFrom")""");

        Check("User", "Role", """NEW."Role" IS NULL OR NEW."Role" NOT IN ('Admin', 'Accountant', 'Employee')""",
            """ "Role" IN ('Admin', 'Accountant', 'Employee') """);
        Check("User", "EmailDomain", """NEW."Email" IS NULL OR LOWER(NEW."Email") NOT LIKE '%@businessesbjerg.com'""",
            """ "Email" IS NOT NULL AND LOWER("Email") LIKE '%@businessesbjerg.com' """);
        Check("HolidayAccount", "AccountType", """NEW."AccountType" IS NULL OR NEW."AccountType" NOT IN ('STATUTORY', 'SIXTH_WEEK')""",
            """ "AccountType" IN ('STATUTORY', 'SIXTH_WEEK') """);
        Check("HolidayRequest", "Status", """NEW."Status" IS NULL OR NEW."Status" NOT IN ('Pending', 'Approved', 'Rejected', 'Cancelled')""",
            """ "Status" IN ('Pending', 'Approved', 'Rejected', 'Cancelled') """);
        CheckPeriod("WorkingSchedule", "ValidFrom", "ValidUntil");
        CheckPeriod("GlobalRuleSet", "ValidFrom", "ValidUntil");
        CheckPeriod("RulePresetPeriod", "ValidFrom", "ValidUntil");
        CheckPeriod("HolidayAccount", "EarningPeriodStart", "EarningPeriodEnd");
        CheckPeriod("HolidayAccount", "UsagePeriodStart", "UsagePeriodEnd");
        CheckPeriod("HolidayRequest", "StartDate", "EndDate");
        CheckPeriod("EmployeeAbsence", "StartDate", "EndDate");

        // For fresh tables, the InitialSchema defines native foreign keys.
        // Legacy SQLite tables lacked them and cannot add them without a rebuild.
        // These SQLite guards preserve old data and enforce future references.
        foreach (var (child, column, parent, key) in new (string, string, string, string)[]
        {
            ("WorkingSchedule", "UserId", "User", "UserId"),
            ("RulePresetPeriod", "RulePresetCode", "RulePreset", "RulePresetCode"),
            ("HolidayAccount", "UserId", "User", "UserId"),
            ("HolidayAccountEntry", "HolidayAccountId", "HolidayAccount", "HolidayAccountId"),
            ("HolidayRequest", "UserId", "User", "UserId"),
            ("HolidayRequest", "ReviewedByUserId", "User", "UserId"),
            ("HolidayCancellationRequest", "HolidayRequestId", "HolidayRequest", "HolidayRequestId"),
            ("HolidayCancellationRequest", "UserId", "User", "UserId"),
            ("HolidayCancellationRequest", "ReviewedByUserId", "User", "UserId"),
            ("HolidayTransferRequest", "UserId", "User", "UserId"),
            ("HolidayTransferRequest", "SourceHolidayAccountId", "HolidayAccount", "HolidayAccountId"),
            ("HolidayTransferRequest", "DestinationHolidayAccountId", "HolidayAccount", "HolidayAccountId"),
            ("HolidayTransferRequest", "ReviewedByUserId", "User", "UserId"),
            ("EmployeeAbsence", "UserId", "User", "UserId"),
            ("EmployeeAbsence", "RecordedByUserId", "User", "UserId"),
            ("AccrualPostingMonth", "UserId", "User", "UserId")
        })
            SqliteReferenceGuard(child, column, parent, key);
    }

    private void CheckPeriod(string table, string start, string end)
    {
        var name = $"Period_{start}_{end}";
        Check(table, name, $"NEW.\"{end}\" < NEW.\"{start}\"", $"\"{end}\" >= \"{start}\"");
    }

    private void Check(string table, string name, string invalidSqlite, string validPostgres)
    {
        foreach (var operation in new[] { "INSERT", "UPDATE" })
            IfDatabase("SQLite").Execute.Sql($"""
                CREATE TRIGGER "TR_{table}_{name}_{operation}" BEFORE {operation} ON "{table}"
                WHEN {invalidSqlite}
                BEGIN SELECT RAISE(ABORT, 'Invalid {table} {name}'); END
                """);

        IfDatabase("Postgres").Execute.Sql($"""
            ALTER TABLE "{table}" ADD CONSTRAINT "CK_{table}_{name}" CHECK ({validPostgres})
            """);
    }

    private void SqliteReferenceGuard(string child, string column, string parent, string key)
    {
        foreach (var operation in new[] { "INSERT", "UPDATE" })
            IfDatabase("SQLite").Execute.Sql($"""
                CREATE TRIGGER "TR_{child}_{column}_FK_{operation}" BEFORE {operation} ON "{child}"
                WHEN NEW."{column}" IS NOT NULL
                    AND NOT EXISTS (SELECT 1 FROM "{parent}" WHERE "{key}" = NEW."{column}")
                BEGIN SELECT RAISE(ABORT, 'Missing {parent} reference'); END
                """);

        IfDatabase("SQLite").Execute.Sql($"""
            CREATE TRIGGER "TR_{parent}_{child}_{column}_FK_DELETE" BEFORE DELETE ON "{parent}"
            WHEN EXISTS (SELECT 1 FROM "{child}" WHERE "{column}" = OLD."{key}")
            BEGIN SELECT RAISE(ABORT, 'Referenced {parent} cannot be deleted'); END
            """);
    }

    public override void Down() => throw new InvalidOperationException(
        "Structural constraints are forward-only; use a new migration to change them.");
}
