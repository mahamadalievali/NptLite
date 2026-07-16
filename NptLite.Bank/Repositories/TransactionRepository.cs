using Microsoft.EntityFrameworkCore;
using NptLite.Bank.Data;
using NptLite.Bank.Models;

namespace NptLite.Bank.Repositories;

/// <summary>
/// Репозиторий для работы с сущностью BankTransaction (банковские транзакции).
/// Реализует интерфейс ITransactionRepository.
/// Отвечает за доступ к данным транзакций в базе данных.
/// </summary>
public class TransactionRepository : ITransactionRepository
{
    // Контекст базы данных для выполнения запросов и операций
    private readonly BankDbContext _context;

    /// <summary>
    /// Конструктор репозитория. Получает контекст БД через Dependency Injection.
    /// </summary>
    /// <param name="context">Контекст базы данных банка</param>
    public TransactionRepository(BankDbContext context) => _context = context;

    /// <summary>
    /// Добавляет несколько транзакций в базу данных одной операцией.
    /// </summary>
    /// <param name="transactions">Коллекция транзакций для добавления</param>
    /// <returns>Task (асинхронная операция)</returns>
    /// <remarks>
    /// Использует AddRangeAsync для массовой вставки, что эффективнее,
    /// чем добавление по одной транзакции в цикле.
    /// </remarks>
    public async Task AddRangeAsync(IEnumerable<BankTransaction> transactions)
    {
        // Добавляем все транзакции в контекст (в память) одной операцией
        await _context.BankTransactions.AddRangeAsync(transactions);
        
        // Сохраняем все изменения в базе данных (одна транзакция БД)
        await _context.SaveChangesAsync();
    }

    /// <summary>
    /// Помечает все транзакции указанного банка как отмененные (reversed).
    /// </summary>
    /// <param name="nptBankId">Идентификатор банка в системе НПТ</param>
    /// <returns>Task (асинхронная операция)</returns>
    /// <remarks>
    /// Используется для отмены (сторнирования) всех операций банка,
    /// например, при блокировке банка или выявлении ошибок.
    /// Транзакции не удаляются, а помечаются флагом IsReversed = true.
    /// </remarks>
    public async Task MarkReversedByNptBankIdAsync(int nptBankId)
    {
        // Находим все транзакции, связанные с указанным банком
        var txs = await _context.BankTransactions
            .Where(t => t.NptBankId == nptBankId)
            .ToListAsync();
        
        // Для каждой транзакции устанавливаем флаг отмены
        foreach (var t in txs) 
            t.IsReversed = true;
        
        // Сохраняем изменения в базе данных
        await _context.SaveChangesAsync();
    }
}