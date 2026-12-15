namespace Business;

// The kinds of change to a holiday balance. A balance is the sum of its entries.
public static class EntryTypes
{
    // Added for each finished month (BalanceService).
    public const string Earned = "Earned";
    // Approved holiday, in negative hours.
    public const string Used = "Used";
    // Holiday from before the system, entered by accounting.
    public const string Opening = "Opening";
    // A correction by accounting, positive or negative.
    public const string Correction = "Correction";
    // Holiday moved to the next holiday year (TransferService).
    public const string Transfer = "Transfer";
}
