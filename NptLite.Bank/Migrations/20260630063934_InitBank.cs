using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NptLite.Bank.Migrations
{
    /// <summary>
    /// Миграция для создания начальной структуры базы данных банка.
    /// Создает все таблицы, индексы и внешние ключи.
    /// </summary>
    /// <remarks>
    /// Миграция создана автоматически командой: dotnet ef migrations add InitBank
    /// Метод Up() применяет изменения, Down() - откатывает их.
    /// </remarks>
    public partial class InitBank : Migration
    {
        /// <summary>
        /// Применяет миграцию к базе данных (создает все таблицы).
        /// Выполняется при команде: dotnet ef database update
        /// </summary>
        /// <param name="migrationBuilder">Строитель для создания SQL-инструкций</param>
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // ========================================================
            // 1. СОЗДАНИЕ ТАБЛИЦЫ "Clients" (Клиенты)
            // ========================================================
            migrationBuilder.CreateTable(
                name: "Clients",  // Имя таблицы в базе данных
                columns: table => new
                {
                    // Первичный ключ (автоинкремент для SQLite)
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    
                    // ИНН клиента (14 символов, обязательное поле)
                    Tin = table.Column<string>(type: "TEXT", maxLength: 14, nullable: false),
                    
                    // Полное наименование/ФИО (255 символов, обязательное)
                    FullName = table.Column<string>(type: "TEXT", maxLength: 255, nullable: false),
                    
                    // ID чата в Telegram для уведомлений (может быть null, если клиент не подписан)
                    TelegramChatId = table.Column<long>(type: "INTEGER", nullable: true)
                },
                constraints: table =>
                {
                    // Устанавливаем первичный ключ
                    table.PrimaryKey("PK_Clients", x => x.Id);
                });

            // ========================================================
            // 2. СОЗДАНИЕ ТАБЛИЦЫ "NptBanks" (Банки-участники НПТ)
            // ========================================================
            migrationBuilder.CreateTable(
                name: "NptBanks",
                columns: table => new
                {
                    // Первичный ключ (автоинкремент)
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    
                    // Регистрационный номер банка (20 символов, уникальный)
                    Number = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    
                    // ИНН банка (обязательное поле)
                    Tin = table.Column<string>(type: "TEXT", nullable: false),
                    
                    // Сумма задолженности (decimal с 2 знаками после запятой)
                    DebtSum = table.Column<decimal>(type: "decimal(15,2)", nullable: false),
                    
                    // Статус по данным ГНС (целочисленный enum)
                    GnsStatus = table.Column<int>(type: "INTEGER", nullable: false),
                    
                    // Внутренний статус банка (например, "Active", "Blocked")
                    InternalStatus = table.Column<string>(type: "TEXT", maxLength: 50, nullable: false),
                    
                    // Количество повторных попыток при ошибках
                    RetryCount = table.Column<int>(type: "INTEGER", nullable: false),
                    
                    // Время последней попытки (может быть null)
                    LastRetryAt = table.Column<DateTime>(type: "TEXT", nullable: true),
                    
                    // Время последнего обновления записи
                    UpdatedAt = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_NptBanks", x => x.Id);
                });

            // ========================================================
            // 3. СОЗДАНИЕ ТАБЛИЦЫ "Accounts" (Банковские счета)
            // ========================================================
            migrationBuilder.CreateTable(
                name: "Accounts",
                columns: table => new
                {
                    // Первичный ключ (автоинкремент)
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    
                    // Внешний ключ на таблицу Clients (владелец счета)
                    ClientId = table.Column<int>(type: "INTEGER", nullable: false),
                    
                    // Текущий баланс счета (decimal с 2 знаками)
                    Balance = table.Column<decimal>(type: "decimal(15,2)", nullable: false),
                    
                    // Флаг блокировки счета (заморозка средств)
                    IsBlocked = table.Column<bool>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Accounts", x => x.Id);
                    
                    // Внешний ключ: ссылается на Clients.Id
                    // При удалении клиента - каскадно удаляем его счета
                    table.ForeignKey(
                        name: "FK_Accounts_Clients_ClientId",
                        column: x => x.ClientId,
                        principalTable: "Clients",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            // ========================================================
            // 4. СОЗДАНИЕ ТАБЛИЦЫ "BankTransactions" (Транзакции)
            // ========================================================
            migrationBuilder.CreateTable(
                name: "BankTransactions",
                columns: table => new
                {
                    // Первичный ключ (автоинкремент)
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    
                    // Внешний ключ на NptBanks (банк-участник транзакции)
                    NptBankId = table.Column<int>(type: "INTEGER", nullable: false),
                    
                    // Внешний ключ на Accounts (счет, участвующий в транзакции)
                    AccountId = table.Column<int>(type: "INTEGER", nullable: false),
                    
                    // Сумма транзакции
                    Amount = table.Column<decimal>(type: "decimal(15,2)", nullable: false),
                    
                    // Номер счета-отправителя (строковое поле для быстрого поиска)
                    FromAccount = table.Column<string>(type: "TEXT", maxLength: 50, nullable: false),
                    
                    // Номер счета-получателя
                    ToAccount = table.Column<string>(type: "TEXT", maxLength: 50, nullable: false),
                    
                    // Тип операции: "Payment", "Transfer", "Refund" и т.д.
                    Type = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    
                    // Дата и время создания транзакции
                    CreatedAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                    
                    // Флаг: была ли транзакция отменена (reversed)
                    IsReversed = table.Column<bool>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BankTransactions", x => x.Id);
                    
                    // Внешний ключ на Accounts (при удалении счета - удаляем его транзакции)
                    table.ForeignKey(
                        name: "FK_BankTransactions_Accounts_AccountId",
                        column: x => x.AccountId,
                        principalTable: "Accounts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    
                    // Внешний ключ на NptBanks (при удалении банка - удаляем его транзакции)
                    table.ForeignKey(
                        name: "FK_BankTransactions_NptBanks_NptBankId",
                        column: x => x.NptBankId,
                        principalTable: "NptBanks",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            // ========================================================
            // 5. СОЗДАНИЕ ИНДЕКСОВ (для ускорения запросов)
            // ========================================================

            // Индекс по ClientId в таблице Accounts (для быстрых JOIN-запросов)
            migrationBuilder.CreateIndex(
                name: "IX_Accounts_ClientId",
                table: "Accounts",
                column: "ClientId");

            // Индекс по AccountId в транзакциях (поиск всех транзакций по счету)
            migrationBuilder.CreateIndex(
                name: "IX_BankTransactions_AccountId",
                table: "BankTransactions",
                column: "AccountId");

            // Индекс по NptBankId в транзакциях (поиск всех транзакций по банку)
            migrationBuilder.CreateIndex(
                name: "IX_BankTransactions_NptBankId",
                table: "BankTransactions",
                column: "NptBankId");

            // Уникальный индекс по ИНН клиента (не может быть дубликатов)
            migrationBuilder.CreateIndex(
                name: "IX_Clients_Tin",
                table: "Clients",
                column: "Tin",
                unique: true);

            // Уникальный индекс по номеру банка (не может быть дубликатов)
            migrationBuilder.CreateIndex(
                name: "IX_NptBanks_Number",
                table: "NptBanks",
                column: "Number",
                unique: true);
        }

        /// <summary>
        /// Откатывает миграцию (удаляет все созданные таблицы).
        /// Выполняется при команде: dotnet ef database update 0
        /// </summary>
        /// <param name="migrationBuilder">Строитель для создания SQL-инструкций удаления</param>
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Удаляем таблицы в обратном порядке (чтобы не нарушить внешние ключи)
            
            // Сначала удаляем транзакции (зависит от счетов и банков)
            migrationBuilder.DropTable(name: "BankTransactions");
            
            // Потом удаляем счета (зависят от клиентов)
            migrationBuilder.DropTable(name: "Accounts");
            
            // Затем удаляем банки (ни от чего не зависят, но транзакции уже удалены)
            migrationBuilder.DropTable(name: "NptBanks");
            
            // И в конце удаляем клиентов
            migrationBuilder.DropTable(name: "Clients");
        }
    }
}