using System.Net.Mail;
using Infra;
using LinqToDB;
using Service;
using Service.Security;

namespace API.Utils;

public class Seeder(
    MyDatabaseConnection db,
    IPasswordHasher passwordHasher,
    IConfiguration configuration,
    IHostEnvironment environment,
    HolidayAccountService holidayAccountService)
{
    public void Seed()
    {
        // System accounts are mandatory in production and optional elsewhere.
        // Existing accounts are never overwritten by configuration changes.
        using (var transaction = db.BeginTransaction())
        {
            SeedSystemUser(UserRoles.Admin, "admin", "SeedAdmin");
            SeedSystemUser(UserRoles.Accountant, "accountant", "SeedAccountant");
            transaction.Commit();
        }

        // Seed Global Rule Sets
        if (!db.GlobalRuleSets.Any())
        {
            db.Insert(new GlobalRuleSet
            {
                GlobalRuleSetId = Guid.NewGuid().ToString(),

                Name = "Global Rule Set Default",

                ValidFrom = new DateOnly(2026, 1, 1),
                ValidUntil = null,

                // General
                FullTimeWeeklyHours = 37m,

                // Statutory holiday: weeks 1–5
                StatutoryAnnualDays = 25m,

                StatutoryEarningStartMonth = 9,
                StatutoryEarningStartDay = 1,

                StatutoryUsageEndMonth = 12,
                StatutoryUsageEndDay = 31,

                // Main holiday
                MainHolidayDays = 15,

                MainHolidayStartMonth = 5,
                MainHolidayStartDay = 1,

                MainHolidayEndMonth = 9,
                MainHolidayEndDay = 30,

                // Notice periods
                MainHolidayNoticeMonths = 3,
                OtherHolidayNoticeMonths = 1,

                // Sixth week
                SixthWeekAnnualHours = 37m,

                SixthWeekEarningStartMonth = 1,
                SixthWeekEarningStartDay = 1,

                SixthWeekUsageStartMonth = 5,
                SixthWeekUsageStartDay = 1,

                SixthWeekUsageEndMonth = 4,
                SixthWeekUsageEndDay = 30,

                // Holiday debt
                MaxStatutoryDebtDays = 5,

                // Transfer deadlines
                HolidayTransfersAllowed = false,
                
                FifthWeekTransferDeadlineMonth = 12,
                FifthWeekTransferDeadlineDay = 31,

                SixthWeekTransferDeadlineMonth = 9,
                SixthWeekTransferDeadlineDay = 30
            });
        }

        // Seed the two Rule Presets / Profiles
        if (!db.RulePresets.Any(p => p.RulePresetCode == RulePreset.Minimum))
        {
            db.Insert(new RulePreset
            {
                RulePresetCode = RulePreset.Minimum,
                Name = "Ferieloven (minimum)"
            });
        }

        if (!db.RulePresets.Any(p => p.RulePresetCode == RulePreset.KlSixthWeek))
        {
            db.Insert(new RulePreset
            {
                RulePresetCode = RulePreset.KlSixthWeek,
                Name = "Ferieloven + 6. ferieuge (KL 05.11 model)"
            });
        }

        // Seed Rule Preset Period = KL SIXTH WEEK
        if (!db.RulePresetPeriods.Any())
        {
            db.Insert(new RulePresetPeriod
            {
                RulePresetPeriodId = Guid.NewGuid().ToString(),
                RulePresetCode = RulePreset.KlSixthWeek,
                ValidFrom = new DateOnly(2026, 1, 1),
                ValidUntil = null
            });
        }

        // The example employee is only for local development and automated tests.
        if (environment.IsProduction())
            return;

        var employeePassword = configuration["SeedEmployee:Password"];
        var employeeEmail = configuration["SeedEmployee:Email"];

        if (!string.IsNullOrEmpty(employeePassword) &&
            !string.IsNullOrEmpty(employeeEmail) &&
            !db.Users.Any(u => u.Role == UserRoles.Employee))
        {
            var employee = new User
            {
                UserId = Guid.NewGuid().ToString(),
                Username = "employee",
                Email = employeeEmail,
                PasswordHash =
                    passwordHasher.HashAndSaltPassword(employeePassword),
                Role = UserRoles.Employee
            };

            using var transaction = db.BeginTransaction();
            
            db.Insert(employee);

            db.Insert(new WorkingSchedule
            {
                WorkingScheduleId = Guid.NewGuid().ToString(),
                UserId = employee.UserId,
                
                ValidFrom = new DateOnly(2026, 1, 1),
                ValidUntil = null,
                
                EmploymentType = WorkingSchedule.FullTime,
                
                MondayFrom = new TimeOnly(8, 0),
                MondayTo = new TimeOnly(15, 30),
                
                TuesdayFrom = new TimeOnly(8, 0),
                TuesdayTo = new TimeOnly(15, 30),
                
                WednesdayFrom = new TimeOnly(8, 0),
                WednesdayTo = new TimeOnly(15, 30),
                
                ThursdayFrom = new TimeOnly(8, 0),
                ThursdayTo = new TimeOnly(15, 30),
                
                FridayFrom = new TimeOnly(8, 0),
                FridayTo = new TimeOnly(15, 00),
            });
            
            holidayAccountService.EnsureAccountsForDate(
                employee.UserId,
                new DateOnly(2026,1,1));
            
            transaction.Commit();
        }
    }

    private void SeedSystemUser(string role, string username, string section)
    {
        var existing = db.Users.Count(u => u.Role == role);
        if (existing > 1)
            throw new InvalidOperationException($"More than one {role} account exists.");
        if (existing == 1)
            return;

        var email = configuration[$"{section}:Email"];
        var password = configuration[$"{section}:Password"];

        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
        {
            if (environment.IsProduction())
                throw new InvalidOperationException(
                    $"A missing {role} account requires {section}:Email and {section}:Password in production.");

            return;
        }

        email = ValidateOrganizationEmail(email, section);

        if (db.Users.Any(u => u.Username == username || u.Email.ToLower() == email))
            throw new InvalidOperationException($"Cannot initialize {role}: username or email is already in use.");

        db.Insert(new User
        {
            UserId = Guid.NewGuid().ToString(),
            Username = username,
            Email = email,
            PasswordHash = passwordHasher.HashAndSaltPassword(password),
            Role = role
        });
    }

    private static string ValidateOrganizationEmail(string email, string section)
    {
        email = email.Trim();

        try
        {
            var address = new MailAddress(email);
            if (address.Address.Equals(email, StringComparison.OrdinalIgnoreCase) &&
                address.Host.Equals("businessesbjerg.com", StringComparison.OrdinalIgnoreCase))
                return email.ToLowerInvariant();
        }
        catch (FormatException)
        {
            // Provide one clear configuration error below.
        }

        throw new InvalidOperationException(
            $"{section}:Email must be a valid @businessesbjerg.com address.");
    }

}