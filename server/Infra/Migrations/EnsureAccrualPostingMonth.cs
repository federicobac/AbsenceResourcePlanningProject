using FluentMigrator;

namespace Infra.Migrations;

// Forward-only repair for PostgreSQL databases created by migration 001.
// Works on SQLite too, without replacing an existing table or its records.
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
                        CONSTRAINT "PK_AccrualPostingMonth" PRIMARY KEY ("UserId", "MonthStart"),
                        CONSTRAINT "FK_AccrualPostingMonth_UserId" FOREIGN KEY ("UserId")
                            REFERENCES "User" ("UserId")
                    )
                    """);
    }

    public override void Down() => throw new InvalidOperationException(
        "This migration creates a required table; rollback would risk data loss.");
}