namespace NptLite.Gns.Telegram;

public interface IGnsTelegramService
{
    Task SendNptAcceptedAsync(string number, string tin, decimal debtSum);
    Task SendNptPaidAsync(string number, decimal sum, decimal paidSumTotal, decimal debtSum, int newStatus);
    Task SendMessageAsync(string message);
}