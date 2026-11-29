using LinqToDB.Mapping;

namespace Data;

// Employment details for a user.
[Table("employees")]
public class Employee
{
    [Column("user_id"), PrimaryKey] public Guid UserId { get; set; }
    [Column("name")] public string Name { get; set; } = "";
    [Column("start_date")] public DateOnly StartDate { get; set; }
    [Column("end_date")] public DateOnly? EndDate { get; set; }
}
