using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ReceiptFish.Web.Migrations
{
    /// <inheritdoc />
    public partial class AddVerifiedUploadIntents : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "StorageVersionId",
                table: "Images",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "UploadIntents",
                columns: table => new
                {
                    UploadIntentId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AccountId = table.Column<long>(type: "bigint", nullable: false),
                    CompanyId = table.Column<long>(type: "bigint", nullable: false),
                    ActorUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    FileName = table.Column<string>(type: "nvarchar(260)", maxLength: 260, nullable: false),
                    ContentType = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    FileSizeBytes = table.Column<long>(type: "bigint", nullable: false),
                    Notes = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    StorageProvider = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    BucketName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    ObjectKey = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    ExpiresUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CompletedImageId = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UploadIntents", x => x.UploadIntentId);
                    table.ForeignKey(
                        name: "FK_UploadIntents_Accounts_AccountId",
                        column: x => x.AccountId,
                        principalTable: "Accounts",
                        principalColumn: "AccountId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_UploadIntents_AspNetUsers_ActorUserId",
                        column: x => x.ActorUserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_UploadIntents_Companies_CompanyId",
                        column: x => x.CompanyId,
                        principalTable: "Companies",
                        principalColumn: "CompanyId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_UploadIntents_Images_CompletedImageId",
                        column: x => x.CompletedImageId,
                        principalTable: "Images",
                        principalColumn: "ImageId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_UploadIntents_AccountId",
                table: "UploadIntents",
                column: "AccountId");

            migrationBuilder.CreateIndex(
                name: "IX_UploadIntents_ActorUserId",
                table: "UploadIntents",
                column: "ActorUserId");

            migrationBuilder.CreateIndex(
                name: "IX_UploadIntents_CompanyId",
                table: "UploadIntents",
                column: "CompanyId");

            migrationBuilder.CreateIndex(
                name: "IX_UploadIntents_CompletedImageId",
                table: "UploadIntents",
                column: "CompletedImageId");

            migrationBuilder.CreateIndex(
                name: "IX_UploadIntents_ObjectKey",
                table: "UploadIntents",
                column: "ObjectKey",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "UploadIntents");

            migrationBuilder.DropColumn(
                name: "StorageVersionId",
                table: "Images");
        }
    }
}
