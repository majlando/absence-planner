using LinqToDB.Mapping;

namespace Data;

// An employee's request for holiday: whole days from one account.
[Table("holiday_requests")]
public class HolidayRequest
{
    [Column("id"), PrimaryKey] public Guid Id { get; set; }
    [Column("user_id")] public Guid UserId { get; set; }
    [Column("account")] public string Account { get; set; } = "";
    [Column("start_date")] public DateOnly StartDate { get; set; }
    [Column("end_date")] public DateOnly EndDate { get; set; }
    [Column("hours")] public decimal Hours { get; set; }
    [Column("status")] public string Status { get; set; } = "";
    [Column("comment")] public string? Comment { get; set; }
}
