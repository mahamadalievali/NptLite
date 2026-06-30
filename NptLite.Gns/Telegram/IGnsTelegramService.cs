namespace NptLite.Gns.Telegram;

public interface IGnsTelegramService
{
    Task SendNptAcceptedAsync(string number, string tin, decimal debtSum);
    Task SendNptPaidAsync(string number, decimal sum, int newStatus);
    Task SendMessageAsync(string message);
}
