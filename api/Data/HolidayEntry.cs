using LinqToDB.Mapping;

namespace Data;

// One change to a holiday balance, e.g. hours earned in a month.
[Table("holiday_entries")]
public class HolidayEntry
{
    [Column("id"), PrimaryKey] public Guid Id { get; set; }
    [Column("user_id")] public Guid UserId { get; set; }
    [Column("account")] public string Account { get; set; } = "";
    [Column("period_start")] public DateOnly PeriodStart { get; set; }
    [Column("date")] public DateOnly Date { get; set; }
    [Column("type")] public string Type { get; set; } = "";
    [Column("hours")] public decimal Hours { get; set; }
}
