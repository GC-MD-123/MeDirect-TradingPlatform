using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

#pragma warning disable CA1814

namespace TradingPlatform.Infrastructure.Database.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "IdempotencyRecords",
                columns: table => new
                {
                    CorrelationId = table.Column<Guid>(type: "uuid", nullable: false),
                    RequestHash = table.Column<string>(type: "text", nullable: false),
                    ResponseBody = table.Column<string>(type: "text", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_IdempotencyRecords", x => x.CorrelationId);
                });

            migrationBuilder.CreateTable(
                name: "Instruments",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Symbol = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    AssetClass = table.Column<int>(type: "integer", nullable: false),
                    Description = table.Column<string>(type: "text", nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Instruments", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "OutboxEvents",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    EventType = table.Column<string>(type: "text", nullable: false),
                    Payload = table.Column<string>(type: "text", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ProcessedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OutboxEvents", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Trades",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    CorrelationId = table.Column<Guid>(type: "uuid", nullable: false),
                    Symbol = table.Column<string>(type: "text", nullable: false),
                    AssetClass = table.Column<int>(type: "integer", nullable: false),
                    Side = table.Column<int>(type: "integer", nullable: false),
                    Quantity = table.Column<decimal>(type: "numeric(18,8)", precision: 18, scale: 8, nullable: false),
                    Price = table.Column<decimal>(type: "numeric(18,8)", precision: 18, scale: 8, nullable: false),
                    Currency = table.Column<string>(type: "text", nullable: false),
                    Notional = table.Column<decimal>(type: "numeric(18,8)", precision: 18, scale: 8, nullable: false),
                    ClientId = table.Column<string>(type: "text", nullable: false),
                    Status = table.Column<int>(type: "integer", nullable: false),
                    ExecutedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    SettlementDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Trades", x => x.Id);
                });

            migrationBuilder.InsertData(
                table: "Instruments",
                columns: new[] { "Id", "AssetClass", "Description", "IsActive", "Symbol" },
                values: new object[,]
                {
                    { 1, 0, "Euro / US Dollar", true, "EURUSD" },
                    { 2, 0, "British Pound / US Dollar", true, "GBPUSD" },
                    { 3, 0, "US Dollar / Japanese Yen", true, "USDJPY" },
                    { 4, 0, "US Dollar / Swiss Franc", true, "USDCHF" },
                    { 5, 0, "Australian Dollar / US Dollar", true, "AUDUSD" },
                    { 6, 1, "Apple Inc.", true, "AAPL" },
                    { 7, 1, "Microsoft Corp.", true, "MSFT" },
                    { 8, 1, "Alphabet Inc.", true, "GOOGL" },
                    { 9, 1, "Amazon.com Inc.", true, "AMZN" },
                    { 10, 1, "Tesla Inc.", true, "TSLA" },
                    { 11, 2, "Bitcoin / US Dollar", true, "BTCUSD" },
                    { 12, 2, "Ethereum / US Dollar", true, "ETHUSD" },
                    { 13, 3, "US 10-Year Treasury", true, "US10Y" },
                    { 14, 3, "US 2-Year Treasury", true, "US2Y" },
                    { 15, 3, "German 10-Year Bund", true, "BUND10Y" },
                    { 16, 4, "Gold / US Dollar", true, "XAUUSD" },
                    { 17, 4, "Silver / US Dollar", true, "XAGUSD" },
                    { 18, 4, "WTI Crude Oil / US Dollar", true, "WTIUSD" }
                });

            migrationBuilder.CreateIndex(
                name: "IX_Instruments_Symbol_AssetClass",
                table: "Instruments",
                columns: new[] { "Symbol", "AssetClass" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_OutboxEvents_ProcessedAt",
                table: "OutboxEvents",
                column: "ProcessedAt");

            migrationBuilder.CreateIndex(
                name: "IX_Trades_CorrelationId",
                table: "Trades",
                column: "CorrelationId",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "IdempotencyRecords");

            migrationBuilder.DropTable(
                name: "Instruments");

            migrationBuilder.DropTable(
                name: "OutboxEvents");

            migrationBuilder.DropTable(
                name: "Trades");
        }
    }
}
