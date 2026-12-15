using LinqToDB.Mapping;

namespace Data;

// A configurable number, e.g. "2.08 days earned per month from 1 September 2020".
// A new start date overrides the old value: old rows are kept as history.
[Table("rules")]
public class Rule
{
    [Column("id"), PrimaryKey] public Guid Id { get; set; }
    [Column("name")] public string Name { get; set; } = "";
    [Column("value")] public decimal Value { get; set; }
    [Column("start_date")] public DateOnly StartDate { get; set; }
}
