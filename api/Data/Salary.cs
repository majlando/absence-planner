using LinqToDB.Mapping;

namespace Data;

// Monthly salary in DKK, from the start date until the next salary starts.
[Table("salaries")]
public class Salary
{
    [Column("id"), PrimaryKey] public Guid Id { get; set; }
    [Column("user_id")] public Guid UserId { get; set; }
    [Column("start_date")] public DateOnly StartDate { get; set; }
    [Column("monthly")] public decimal Monthly { get; set; }
}
