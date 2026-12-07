using LinqToDB.Mapping;

namespace Infra;

public class PublicHolidayImportYear
{
    [PrimaryKey] public int Year { get; set; }
    public DateTime ImportedAtUtc { get; set; }
}