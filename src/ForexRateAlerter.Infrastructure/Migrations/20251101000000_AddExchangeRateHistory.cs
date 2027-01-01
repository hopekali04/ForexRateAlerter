using ForexRateAlerter.Infrastructure.Data;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ForexRateAlerter.Infrastructure.Migrations
{
    /// <summary>
    /// Guarded, because databases set up while migrations were untracked may already have this table.
    /// </summary>
    [DbContext(typeof(ApplicationDbContext))]
    [Migration("20251101000000_AddExchangeRateHistory")]
    public class AddExchangeRateHistory : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                @"IF OBJECT_ID(N'[ExchangeRateHistory]') IS NULL
BEGIN
    CREATE TABLE [ExchangeRateHistory] (
        [Id] int NOT NULL IDENTITY(1, 1),
        [BaseCurrency] nchar(3) NOT NULL,
        [TargetCurrency] nchar(3) NOT NULL,
        [Rate] decimal(18,6) NOT NULL,
        [CreatedAt] datetime2 NOT NULL,
        [Source] nvarchar(50) NOT NULL,
        CONSTRAINT [PK_ExchangeRateHistory] PRIMARY KEY ([Id])
    );
    CREATE INDEX [IX_ExchangeRateHistory_BaseCurrency_TargetCurrency_CreatedAt]
        ON [ExchangeRateHistory] ([BaseCurrency], [TargetCurrency], [CreatedAt]);
END"
            );
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(name: "ExchangeRateHistory");
        }
    }
}
