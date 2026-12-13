using LinqToDB.Mapping;

namespace Data;

// An employee's request to move holiday hours to the next weeks 1–5 holiday year.
[Table("transfer_requests")]
public class TransferRequest
{
    [Column("id"), PrimaryKey] public Guid Id { get; set; }
    [Column("user_id")] public Guid UserId { get; set; }
    [Column("period_start")] public DateOnly PeriodStart { get; set; }
    [Column("hours")] public decimal Hours { get; set; }
    [Column("status")] public string Status { get; set; } = "";
    [Column("comment")] public string? Comment { get; set; }
}
