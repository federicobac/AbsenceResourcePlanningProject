using Facet;
using Infra;

namespace Service;

[Facet(sourceType:typeof(User),exclude:[nameof(User.PasswordHash)])]
public partial class UserDto;

public record PagedUsersDto(
    List<UserDto> Items,
    int TotalCount,
    int Page,
    int PageSize);

[Facet(sourceType:typeof(HolidayDate))]
public partial class HolidayDateDto;

[Facet(sourceType:typeof(WorkingSchedule))]
public partial class WorkingScheduleDto;

[Facet(sourceType:typeof(GlobalRuleSet))]
public partial class GlobalRuleSetDto;

[Facet(sourceType:typeof(RulePreset))]
public partial class RulePresetDto;

[Facet(sourceType:typeof(RulePresetPeriod))]
public partial class RulePresetPeriodDto;

[Facet(sourceType:typeof(HolidayAccount))]
public partial class HolidayAccountDto;

[Facet(sourceType:typeof(HolidayAccountEntry))]
public partial class HolidayAccountEntryDto;

public record HolidayDeductionDayDto(
    DateOnly Date, 
    decimal Hours
);

public record HolidayDeductionPreviewDto(
    string UserId,
    DateOnly StartDate,
    DateOnly EndDate,
    int WorkingDays,
    decimal TotalHours,
    List<HolidayDeductionDayDto> Days
);

[Facet(sourceType: typeof(HolidayRequest), exclude: nameof(HolidayRequest.Employee))]
public partial class HolidayRequestDto
{
    public string? EmployeeUsername { get; set; }
}

public record ProjectedHolidayAccountDto(
    string AccountType,
    DateOnly EarningPeriodStart,
    DateOnly EarningPeriodEnd,
    DateOnly UsagePeriodEnd,
    decimal EarnedHours,
    decimal OtherEntriesHours,
    decimal BalanceHours
);

public record ProjectedHolidayBalanceDto(
    string UserId,
    string AccountType,
    DateOnly AsOfDate,
    decimal TotalHours,
    List<ProjectedHolidayAccountDto> Accounts
);

public record HolidayDebtRecoveryDto(
    DateOnly RecoveryDeadline,
    decimal ProjectedBalanceHours
);

public record HolidayFundingPreviewDto(
    HolidayDeductionPreviewDto Deduction, 
    decimal BalanceAfterRequestHours,
    bool RequiresDebt,
    decimal PeakDebtHours,
    decimal DebtLimitHours,
    List<HolidayDebtRecoveryDto> Recoveries
);

[Facet(sourceType: typeof(HolidayCancellationRequest),
    exclude:
    [
        nameof(HolidayCancellationRequest.Employee),
        nameof(HolidayCancellationRequest.Holiday)
    ])]
public partial class HolidayCancellationRequestDto
{
    public string? EmployeeUsername { get; set; }
    public DateOnly? HolidayStartDate { get; set; }
    public DateOnly? HolidayEndDate { get; set; }
}

[Facet(
    sourceType: typeof(HolidayTransferRequest),
    exclude: nameof(HolidayTransferRequest.Employee))]
public partial class HolidayTransferRequestDto
{
    public string? EmployeeUsername { get; set; }
}

public record HolidayTransferPreviewDto(
    string SourceHolidayAccountId,
    string AccountType,
    DateOnly TransferDeadline,
    decimal ProjectedRemainingHours,
    decimal MaximumTransferableHours,
    bool TransfersAllowed
);

[Facet(sourceType:typeof(EmployeeAbsence))]
public partial class EmployeeAbsenceDto;

public record HolidayBalanceTypeOverviewDto(
    string AccountType,
    decimal AvailableTodayHours,
    decimal EarnedNotYetUsableHours,
    decimal ApprovedFutureHolidayHours,
    decimal ProjectedBalanceHours,
    List<ProjectedHolidayAccountDto> CurrentAccounts,
    List<ProjectedHolidayAccountDto> ProjectedAccounts
);

public record HolidayBalanceOverviewDto(
    string UserId,
    DateOnly AsOfDate,
    DateOnly ProjectionDate,
    List<HolidayBalanceTypeOverviewDto> Balances
);

public record EmployeeHolidayCalendarEntryDto(
    string UserId,
    string Username,
    DateOnly StartDate,
    DateOnly EndDate
);

public record SharedHolidayCalendarDto(
    DateOnly StartDate,
    DateOnly EndDate,
    List<EmployeeHolidayCalendarEntryDto> ApprovedHolidays,
    List<HolidayDateDto> NonWorkingDays
);