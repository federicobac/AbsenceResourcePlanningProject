using Facet;
using Infra;

namespace Service.RequestDtos;

[Facet(
    sourceType: typeof(EmployeeAbsence),
    exclude:
    [
        nameof(EmployeeAbsence.EmployeeAbsenceId),
        nameof(EmployeeAbsence.UserId),
        nameof(EmployeeAbsence.AccrualEligible),
        nameof(EmployeeAbsence.RecordedByUserId),
        nameof(EmployeeAbsence.CreatedAtUtc)
    ])]
public partial class CreateEmployeeAbsenceRequestDto;