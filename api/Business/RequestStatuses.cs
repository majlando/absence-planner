namespace Business;

// A request starts as Pending. Accounting approves or rejects it.
// Approved holiday that hasn't started can be cancelled: the employee asks (CancelRequested),
// and accounting approves (Cancelled) or rejects (back to Approved).
public static class RequestStatuses
{
    public const string Pending = "Pending";
    public const string Approved = "Approved";
    public const string Rejected = "Rejected";
    public const string Withdrawn = "Withdrawn";
    public const string CancelRequested = "CancelRequested";
    public const string Cancelled = "Cancelled";
}
