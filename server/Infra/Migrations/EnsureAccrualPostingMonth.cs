using FluentMigrator;

namespace Infra.Migrations;

[Migration(202612090003)]
public sealed class EnsureAccrualPostingMonth : Migration
{
    public override void Up()
    {
        Execute.Sql("""
                    CREATE TABLE IF NOT EXISTS "AccrualPostingMonth" (
                        "UserId" VARCHAR(255) NOT NULL,
                        "MonthStart" DATE NOT NULL,
                        "CompletedAtUtc" TIMESTAMPTZ NOT NULL,

                        CONSTRAINT "PK_AccrualPostingMonth"
                            PRIMARY KEY ("UserId", "MonthStart"),

                        CONSTRAINT "FK_AccrualPostingMonth_UserId"
                            FOREIGN KEY ("UserId")
                            REFERENCES "User" ("UserId")
                    )
                    """);
    }

    public override void Down() =>
        throw new InvalidOperationException(
            "Rollback would risk data loss.");
}