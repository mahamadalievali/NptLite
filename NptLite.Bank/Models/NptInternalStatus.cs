namespace NptLite.Bank.Models;

public static class NptInternalStatus
{
    public const string New                    = "New";
    public const string WaitingFunds           = "WaitingFunds";
    public const string Paid                   = "Paid";
    public const string ClosedExternally       = "ClosedExternally";
    public const string WaitingGnsConfirmation = "WaitingGnsConfirmation";
    public const string ErrorClientNotFound    = "ErrorClientNotFound";
    public const string ErrorAccountNotFound   = "ErrorAccountNotFound";
    public const string ErrorAccountBlocked    = "ErrorAccountBlocked";
}
