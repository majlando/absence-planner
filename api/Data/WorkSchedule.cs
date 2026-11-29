using LinqToDB.Mapping;

namespace Data;

// Hours per weekday, from the start date until the next schedule starts.
[Table("work_schedules")]
public class WorkSchedule
{
    [Column("id"), PrimaryKey] public Guid Id { get; set; }
    [Column("user_id")] public Guid UserId { get; set; }
    [Column("start_date")] public DateOnly StartDate { get; set; }
    [Column("monday")] public decimal Monday { get; set; }
    [Column("tuesday")] public decimal Tuesday { get; set; }
    [Column("wednesday")] public decimal Wednesday { get; set; }
    [Column("thursday")] public decimal Thursday { get; set; }
    [Column("friday")] public decimal Friday { get; set; }
    [Column("saturday")] public decimal Saturday { get; set; }
    [Column("sunday")] public decimal Sunday { get; set; }
}
