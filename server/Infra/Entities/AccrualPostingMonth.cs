using LinqToDB.Mapping;

namespace Infra;

public class AccrualPostingMonth
{
    [PrimaryKey(0)]
    public string UserId { get; set; } = null!;

    [PrimaryKey(1)]
    public DateOnly MonthStart { get; set; }

    public DateTime CompletedAtUtc { get; set; }
}