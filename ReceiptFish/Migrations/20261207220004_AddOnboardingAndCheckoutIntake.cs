using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ReceiptFish.Web.Migrations
{
    /// <inheritdoc />
    public partial class AddOnboardingAndCheckoutIntake : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "RegistrationDrafts",
                columns: table => new
                {
                    RegistrationDraftId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Email = table.Column<string>(type: "nvarchar(320)", maxLength: 320, nullable: false),
                    RegistrantName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    FirmName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    PhoneNumber = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: true),
                    BillingAddressJson = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    SelectedSubscriptionPlaceholder = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    Status = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    CreatedUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    UpdatedUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RegistrationDrafts", x => x.RegistrationDraftId);
                });

            migrationBuilder.CreateTable(
                name: "SubscriptionCheckoutAttempts",
                columns: table => new
                {
                    SubscriptionCheckoutAttemptId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    RegistrationDraftId = table.Column<long>(type: "bigint", nullable: false),
                    PaymentProcessor = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    ProcessorSessionId = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    ProcessorPaymentIntentId = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    Amount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Currency = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    Status = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    FailureReason = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    CreatedUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    UpdatedUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SubscriptionCheckoutAttempts", x => x.SubscriptionCheckoutAttemptId);
                    table.ForeignKey(
                        name: "FK_SubscriptionCheckoutAttempts_RegistrationDrafts_RegistrationDraftId",
                        column: x => x.RegistrationDraftId,
                        principalTable: "RegistrationDrafts",
                        principalColumn: "RegistrationDraftId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_RegistrationDrafts_Email_Status",
                table: "RegistrationDrafts",
                columns: new[] { "Email", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_SubscriptionCheckoutAttempts_RegistrationDraftId_Status",
                table: "SubscriptionCheckoutAttempts",
                columns: new[] { "RegistrationDraftId", "Status" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "SubscriptionCheckoutAttempts");

            migrationBuilder.DropTable(
                name: "RegistrationDrafts");
        }
    }
}
