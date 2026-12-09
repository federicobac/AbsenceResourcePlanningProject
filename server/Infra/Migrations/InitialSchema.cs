using FluentMigrator;

namespace Infra.Migrations;

[Migration(202612090001)]
public sealed class InitialSchema : Migration
{
    // Existing SQLite installations are baselined without dropping their data.
    // A partially initialized schema is not safe to adopt.
    public override void Up()
    {
        var tables = new[]
        {
            "User",
            "RulePreset",
            "GlobalRuleSet",
            "HolidayDate",
            "PublicHolidayImportYear",
            "WorkingSchedule",
            "RulePresetPeriod",
            "HolidayAccount",
            "HolidayAccountEntry",
            "HolidayRequest",
            "HolidayCancellationRequest",
            "HolidayTransferRequest",
            "EmployeeAbsence",
            "AccrualPostingMonth",
        };

        // Checks for existing tables
        var present = tables.Count(table => Schema.Table(table).Exists());
        if (present > 0)
        {
            if (present != tables.Length)
                throw new InvalidOperationException("Partial legacy schema found. Restore/repair it before migration.");

            return; // Adopt all 14 existing tables; keep all existing records.
        }

        Create.Table("User")
           .WithColumn("UserId").AsString(255).PrimaryKey().NotNullable()
           .WithColumn("Username").AsString(255).NotNullable()
           .WithColumn("Email").AsString(255).NotNullable()
           .WithColumn("PasswordHash").AsString(255).NotNullable()
           .WithColumn("Role").AsString(255).NotNullable();

        Create.Table("RulePreset")
           .WithColumn("RulePresetCode").AsString(255).PrimaryKey().NotNullable()
           .WithColumn("Name").AsString(255).NotNullable();

        Create.Table("GlobalRuleSet")
           .WithColumn("GlobalRuleSetId").AsString(255).PrimaryKey().NotNullable()
           .WithColumn("Name").AsString(255).NotNullable()
           .WithColumn("ValidFrom").AsDate().NotNullable()
           .WithColumn("ValidUntil").AsDate().Nullable()
           .WithColumn("FullTimeWeeklyHours").AsDecimal(20, 8).NotNullable()
           .WithColumn("StatutoryAnnualDays").AsDecimal(20, 8).NotNullable()
           .WithColumn("StatutoryEarningStartMonth").AsInt32().NotNullable()
           .WithColumn("StatutoryEarningStartDay").AsInt32().NotNullable()
           .WithColumn("StatutoryUsageEndMonth").AsInt32().NotNullable()
           .WithColumn("StatutoryUsageEndDay").AsInt32().NotNullable()
           .WithColumn("MainHolidayDays").AsInt32().NotNullable()
           .WithColumn("MainHolidayStartMonth").AsInt32().NotNullable()
           .WithColumn("MainHolidayStartDay").AsInt32().NotNullable()
           .WithColumn("MainHolidayEndMonth").AsInt32().NotNullable()
           .WithColumn("MainHolidayEndDay").AsInt32().NotNullable()
           .WithColumn("MainHolidayNoticeMonths").AsInt32().NotNullable()
           .WithColumn("OtherHolidayNoticeMonths").AsInt32().NotNullable()
           .WithColumn("SixthWeekAnnualHours").AsDecimal(20, 8).NotNullable()
           .WithColumn("SixthWeekEarningStartMonth").AsInt32().NotNullable()
           .WithColumn("SixthWeekEarningStartDay").AsInt32().NotNullable()
           .WithColumn("SixthWeekUsageStartMonth").AsInt32().NotNullable()
           .WithColumn("SixthWeekUsageStartDay").AsInt32().NotNullable()
           .WithColumn("SixthWeekUsageEndMonth").AsInt32().NotNullable()
           .WithColumn("SixthWeekUsageEndDay").AsInt32().NotNullable()
           .WithColumn("MaxStatutoryDebtDays").AsInt32().NotNullable()
           .WithColumn("HolidayTransfersAllowed").AsBoolean().NotNullable()
           .WithColumn("FifthWeekTransferDeadlineMonth").AsInt32().NotNullable()
           .WithColumn("FifthWeekTransferDeadlineDay").AsInt32().NotNullable()
           .WithColumn("SixthWeekTransferDeadlineMonth").AsInt32().NotNullable()
           .WithColumn("SixthWeekTransferDeadlineDay").AsInt32().NotNullable();

        Create.Table("HolidayDate")
           .WithColumn("HolidayDateId").AsString(255).PrimaryKey().NotNullable()
           .WithColumn("Date").AsDate().NotNullable()
           .WithColumn("Name").AsString(255).NotNullable()
           .WithColumn("Type").AsString(255).NotNullable();

        Create.Table("PublicHolidayImportYear")
           .WithColumn("Year").AsInt32().PrimaryKey().NotNullable()
           .WithColumn("ImportedAtUtc").AsDateTime2().NotNullable();

        Create.Table("WorkingSchedule")
           .WithColumn("WorkingScheduleId").AsString(255).PrimaryKey().NotNullable()
           .WithColumn("UserId").AsString(255).NotNullable().ForeignKey("FK_WorkingSchedule_UserId", "User", "UserId")
           .WithColumn("ValidFrom").AsDate().NotNullable()
           .WithColumn("ValidUntil").AsDate().Nullable()
           .WithColumn("EmploymentType").AsString(255).NotNullable()
           .WithColumn("MondayFrom").AsTime().Nullable()
           .WithColumn("MondayTo").AsTime().Nullable()
           .WithColumn("TuesdayFrom").AsTime().Nullable()
           .WithColumn("TuesdayTo").AsTime().Nullable()
           .WithColumn("WednesdayFrom").AsTime().Nullable()
           .WithColumn("WednesdayTo").AsTime().Nullable()
           .WithColumn("ThursdayFrom").AsTime().Nullable()
           .WithColumn("ThursdayTo").AsTime().Nullable()
           .WithColumn("FridayFrom").AsTime().Nullable()
           .WithColumn("FridayTo").AsTime().Nullable();

        Create.Table("RulePresetPeriod")
           .WithColumn("RulePresetPeriodId").AsString(255).PrimaryKey().NotNullable()
           .WithColumn("RulePresetCode").AsString(255).NotNullable().ForeignKey("FK_RulePresetPeriod_RulePresetCode", "RulePreset", "RulePresetCode")
           .WithColumn("ValidFrom").AsDate().NotNullable()
           .WithColumn("ValidUntil").AsDate().Nullable();

        Create.Table("HolidayAccount")
           .WithColumn("HolidayAccountId").AsString(255).PrimaryKey().NotNullable()
           .WithColumn("UserId").AsString(255).NotNullable().ForeignKey("FK_HolidayAccount_UserId", "User", "UserId")
           .WithColumn("AccountType").AsString(255).NotNullable()
           .WithColumn("EarningPeriodStart").AsDate().NotNullable()
           .WithColumn("EarningPeriodEnd").AsDate().NotNullable()
           .WithColumn("UsagePeriodStart").AsDate().NotNullable()
           .WithColumn("UsagePeriodEnd").AsDate().NotNullable();

        Create.Table("HolidayAccountEntry")
           .WithColumn("HolidayAccountEntryId").AsString(255).PrimaryKey().NotNullable()
           .WithColumn("HolidayAccountId").AsString(255).NotNullable().ForeignKey("FK_HolidayAccountEntry_HolidayAccountId", "HolidayAccount", "HolidayAccountId")
           .WithColumn("EffectiveDate").AsDate().NotNullable()
           .WithColumn("EntryType").AsString(255).NotNullable()
           .WithColumn("Hours").AsDecimal(20, 8).NotNullable()
           .WithColumn("ReferenceId").AsString(255).Nullable()
           .WithColumn("CreatedAtUtc").AsDateTime2().NotNullable();

        Create.Table("HolidayRequest")
           .WithColumn("HolidayRequestId").AsString(255).PrimaryKey().NotNullable()
           .WithColumn("UserId").AsString(255).NotNullable().ForeignKey("FK_HolidayRequest_UserId", "User", "UserId")
           .WithColumn("AccountType").AsString(255).NotNullable()
           .WithColumn("StartDate").AsDate().NotNullable()
           .WithColumn("EndDate").AsDate().NotNullable()
           .WithColumn("RequestedHours").AsDecimal(20, 8).NotNullable()
           .WithColumn("Status").AsString(255).NotNullable()
           .WithColumn("Comment").AsString(255).Nullable()
           .WithColumn("CreatedAtUtc").AsDateTime2().NotNullable()
           .WithColumn("ReviewedByUserId").AsString(255).Nullable().ForeignKey("FK_HolidayRequest_ReviewedByUserId", "User", "UserId")
           .WithColumn("ReviewedAtUtc").AsDateTime2().Nullable()
           .WithColumn("ReviewComment").AsString(255).Nullable()
           .WithColumn("DebtAuthorized").AsBoolean().NotNullable();

        Create.Table("HolidayCancellationRequest")
           .WithColumn("HolidayCancellationRequestId").AsString(255).PrimaryKey().NotNullable()
           .WithColumn("HolidayRequestId").AsString(255).NotNullable().ForeignKey("FK_HolidayCancellationRequest_HolidayRequestId", "HolidayRequest", "HolidayRequestId")
           .WithColumn("UserId").AsString(255).NotNullable().ForeignKey("FK_HolidayCancellationRequest_UserId", "User", "UserId")
           .WithColumn("Reason").AsString(255).Nullable()
           .WithColumn("Status").AsString(255).NotNullable()
           .WithColumn("CreatedAtUtc").AsDateTime2().NotNullable()
           .WithColumn("ReviewedByUserId").AsString(255).Nullable().ForeignKey("FK_HolidayCancellationRequest_ReviewedByUserId", "User", "UserId")
           .WithColumn("ReviewedAtUtc").AsDateTime2().Nullable()
           .WithColumn("ReviewComment").AsString(255).Nullable();

        Create.Table("HolidayTransferRequest")
           .WithColumn("HolidayTransferRequestId").AsString(255).PrimaryKey().NotNullable()
           .WithColumn("UserId").AsString(255).NotNullable().ForeignKey("FK_HolidayTransferRequest_UserId", "User", "UserId")
           .WithColumn("SourceHolidayAccountId").AsString(255).NotNullable().ForeignKey("FK_HolidayTransferRequest_SourceHolidayAccountId", "HolidayAccount", "HolidayAccountId")
           .WithColumn("AccountType").AsString(255).NotNullable()
           .WithColumn("DestinationHolidayAccountId").AsString(255).Nullable().ForeignKey("FK_HolidayTransferRequest_DestinationHolidayAccountId", "HolidayAccount", "HolidayAccountId")
           .WithColumn("RequestedHours").AsDecimal(20, 8).NotNullable()
           .WithColumn("Reason").AsString(255).Nullable()
           .WithColumn("Status").AsString(255).NotNullable()
           .WithColumn("CreatedAtUtc").AsDateTime2().NotNullable()
           .WithColumn("WrittenAgreementReference").AsString(255).Nullable()
           .WithColumn("ReviewedByUserId").AsString(255).Nullable().ForeignKey("FK_HolidayTransferRequest_ReviewedByUserId", "User", "UserId")
           .WithColumn("ReviewedAtUtc").AsDateTime2().Nullable()
           .WithColumn("ReviewComment").AsString(255).Nullable();

        Create.Table("EmployeeAbsence")
           .WithColumn("EmployeeAbsenceId").AsString(255).PrimaryKey().NotNullable()
           .WithColumn("UserId").AsString(255).NotNullable().ForeignKey("FK_EmployeeAbsence_UserId", "User", "UserId")
           .WithColumn("AbsenceType").AsString(255).NotNullable()
           .WithColumn("StartDate").AsDate().NotNullable()
           .WithColumn("EndDate").AsDate().NotNullable()
           .WithColumn("AbsentHours").AsDecimal(20, 8).Nullable()
           .WithColumn("AccrualEligible").AsBoolean().NotNullable()
           .WithColumn("Comment").AsString(255).Nullable()
           .WithColumn("RecordedByUserId").AsString(255).NotNullable().ForeignKey("FK_EmployeeAbsence_RecordedByUserId", "User", "UserId")
           .WithColumn("CreatedAtUtc").AsDateTime2().NotNullable();

        // A composite primary key must be declared in CREATE TABLE for SQLite.
        IfDatabase("SQLite").Execute.Sql(@"
            CREATE TABLE ""AccrualPostingMonth"" (
                ""UserId"" TEXT NOT NULL,
                ""MonthStart"" DATE NOT NULL,
                ""CompletedAtUtc"" DATETIME NOT NULL,
                PRIMARY KEY (""UserId"", ""MonthStart""),
                FOREIGN KEY (""UserId"") REFERENCES ""User"" (""UserId"")
            )");

        IfDatabase("Postgres").Execute.Sql(@"
            CREATE TABLE ""AccrualPostingMonth"" (
                ""UserId"" VARCHAR(255) NOT NULL,
                ""MonthStart"" DATE NOT NULL,
                ""CompletedAtUtc"" TIMESTAMP NOT NULL,
                CONSTRAINT ""PK_AccrualPostingMonth"" PRIMARY KEY (""UserId"", ""MonthStart""),
                CONSTRAINT ""FK_AccrualPostingMonth_UserId"" FOREIGN KEY (""UserId"")
                    REFERENCES ""User"" (""UserId"")
            )");
    }

    public override void Down() => throw new InvalidOperationException(
        "Initial schema rollback is destructive. Restore from a database backup instead.");
}
