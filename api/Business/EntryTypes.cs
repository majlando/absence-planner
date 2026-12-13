namespace Business;

// The kinds of change to a holiday balance.
public static class EntryTypes
{
    public const string Earned = "Earned";
    public const string Used = "Used";
    public const string Opening = "Opening";
    public const string Correction = "Correction";
    // Holiday moved to the next holiday year (TransferService).
    public const string Transfer = "Transfer";
}
