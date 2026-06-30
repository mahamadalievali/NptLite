using NptLite.Shared.Dtos;
namespace NptLite.Bank.Telegram;
public interface IBankTelegramService
{
    Task SendReceiptAsync(ReceiptDto receipt);
    Task SendErrorAsync(string message);
}
