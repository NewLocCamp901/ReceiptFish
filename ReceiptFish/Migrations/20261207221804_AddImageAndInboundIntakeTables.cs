using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ReceiptFish.Web.Migrations
{
    /// <inheritdoc />
    public partial class AddImageAndInboundIntakeTables : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Images",
                columns: table => new
                {
                    ImageId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    AccountId = table.Column<long>(type: "bigint", nullable: false),
                    CompanyId = table.Column<long>(type: "bigint", nullable: false),
                    UploadedByUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    SourceType = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    FileName = table.Column<string>(type: "nvarchar(260)", maxLength: 260, nullable: false),
                    ContentType = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    FileSizeBytes = table.Column<long>(type: "bigint", nullable: false),
                    StorageProvider = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    ObjectKey = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    BucketName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    InputText = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    MetadataJson = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    UploadedUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CreatedUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    UpdatedUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Images", x => x.ImageId);
                    table.ForeignKey(
                        name: "FK_Images_Accounts_AccountId",
                        column: x => x.AccountId,
                        principalTable: "Accounts",
                        principalColumn: "AccountId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Images_AspNetUsers_UploadedByUserId",
                        column: x => x.UploadedByUserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Images_Companies_CompanyId",
                        column: x => x.CompanyId,
                        principalTable: "Companies",
                        principalColumn: "CompanyId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "InboundEmailMessages",
                columns: table => new
                {
                    InboundEmailMessageId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    AccountId = table.Column<long>(type: "bigint", nullable: true),
                    ResolvedCompanyId = table.Column<long>(type: "bigint", nullable: true),
                    ResolvedClientUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                    SenderEmail = table.Column<string>(type: "nvarchar(320)", maxLength: 320, nullable: false),
                    Subject = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    BodyText = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    ProcessingStatus = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    ReceivedUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    ProcessedUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    ErrorMessage = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_InboundEmailMessages", x => x.InboundEmailMessageId);
                    table.ForeignKey(
                        name: "FK_InboundEmailMessages_Accounts_AccountId",
                        column: x => x.AccountId,
                        principalTable: "Accounts",
                        principalColumn: "AccountId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_InboundEmailMessages_AspNetUsers_ResolvedClientUserId",
                        column: x => x.ResolvedClientUserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_InboundEmailMessages_Companies_ResolvedCompanyId",
                        column: x => x.ResolvedCompanyId,
                        principalTable: "Companies",
                        principalColumn: "CompanyId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "InboundSmsMessages",
                columns: table => new
                {
                    InboundSmsMessageId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    AccountId = table.Column<long>(type: "bigint", nullable: true),
                    ResolvedCompanyId = table.Column<long>(type: "bigint", nullable: true),
                    ResolvedClientUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                    SenderPhoneNumber = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    MessageBody = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    MediaCount = table.Column<int>(type: "int", nullable: false),
                    ProcessingStatus = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    ReceivedUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    ProcessedUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    ErrorMessage = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_InboundSmsMessages", x => x.InboundSmsMessageId);
                    table.ForeignKey(
                        name: "FK_InboundSmsMessages_Accounts_AccountId",
                        column: x => x.AccountId,
                        principalTable: "Accounts",
                        principalColumn: "AccountId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_InboundSmsMessages_AspNetUsers_ResolvedClientUserId",
                        column: x => x.ResolvedClientUserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_InboundSmsMessages_Companies_ResolvedCompanyId",
                        column: x => x.ResolvedCompanyId,
                        principalTable: "Companies",
                        principalColumn: "CompanyId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "RegisteredSenderMappings",
                columns: table => new
                {
                    RegisteredSenderMappingId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    AccountId = table.Column<long>(type: "bigint", nullable: false),
                    SenderEmail = table.Column<string>(type: "nvarchar(320)", maxLength: 320, nullable: true),
                    SenderPhoneNumber = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: true),
                    CompanyId = table.Column<long>(type: "bigint", nullable: true),
                    ClientUserId = table.Column<string>(type: "nvarchar(450)", nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    CreatedUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    UpdatedUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RegisteredSenderMappings", x => x.RegisteredSenderMappingId);
                    table.ForeignKey(
                        name: "FK_RegisteredSenderMappings_Accounts_AccountId",
                        column: x => x.AccountId,
                        principalTable: "Accounts",
                        principalColumn: "AccountId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_RegisteredSenderMappings_AspNetUsers_ClientUserId",
                        column: x => x.ClientUserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_RegisteredSenderMappings_Companies_CompanyId",
                        column: x => x.CompanyId,
                        principalTable: "Companies",
                        principalColumn: "CompanyId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ImageAccessRules",
                columns: table => new
                {
                    ImageAccessRuleId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    AccountId = table.Column<long>(type: "bigint", nullable: false),
                    ImageId = table.Column<long>(type: "bigint", nullable: false),
                    UserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    CanRead = table.Column<bool>(type: "bit", nullable: false),
                    CanWrite = table.Column<bool>(type: "bit", nullable: false),
                    CanDelete = table.Column<bool>(type: "bit", nullable: false),
                    GrantedByUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    CreatedUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ImageAccessRules", x => x.ImageAccessRuleId);
                    table.ForeignKey(
                        name: "FK_ImageAccessRules_Accounts_AccountId",
                        column: x => x.AccountId,
                        principalTable: "Accounts",
                        principalColumn: "AccountId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ImageAccessRules_AspNetUsers_GrantedByUserId",
                        column: x => x.GrantedByUserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ImageAccessRules_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ImageAccessRules_Images_ImageId",
                        column: x => x.ImageId,
                        principalTable: "Images",
                        principalColumn: "ImageId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ImageRevisions",
                columns: table => new
                {
                    ImageRevisionId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ImageId = table.Column<long>(type: "bigint", nullable: false),
                    AccountId = table.Column<long>(type: "bigint", nullable: false),
                    EditedByUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    PreviousObjectKey = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    NewObjectKey = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    RevisionNotes = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    CreatedUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ImageRevisions", x => x.ImageRevisionId);
                    table.ForeignKey(
                        name: "FK_ImageRevisions_Accounts_AccountId",
                        column: x => x.AccountId,
                        principalTable: "Accounts",
                        principalColumn: "AccountId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ImageRevisions_AspNetUsers_EditedByUserId",
                        column: x => x.EditedByUserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ImageRevisions_Images_ImageId",
                        column: x => x.ImageId,
                        principalTable: "Images",
                        principalColumn: "ImageId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "InboundEmailAttachments",
                columns: table => new
                {
                    InboundEmailAttachmentId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    InboundEmailMessageId = table.Column<long>(type: "bigint", nullable: false),
                    ImageId = table.Column<long>(type: "bigint", nullable: true),
                    FileName = table.Column<string>(type: "nvarchar(260)", maxLength: 260, nullable: false),
                    ContentType = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    FileSizeBytes = table.Column<long>(type: "bigint", nullable: false),
                    CreatedUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_InboundEmailAttachments", x => x.InboundEmailAttachmentId);
                    table.ForeignKey(
                        name: "FK_InboundEmailAttachments_Images_ImageId",
                        column: x => x.ImageId,
                        principalTable: "Images",
                        principalColumn: "ImageId",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_InboundEmailAttachments_InboundEmailMessages_InboundEmailMessageId",
                        column: x => x.InboundEmailMessageId,
                        principalTable: "InboundEmailMessages",
                        principalColumn: "InboundEmailMessageId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "InboundSmsAttachments",
                columns: table => new
                {
                    InboundSmsAttachmentId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    InboundSmsMessageId = table.Column<long>(type: "bigint", nullable: false),
                    ImageId = table.Column<long>(type: "bigint", nullable: true),
                    MediaUrl = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    ContentType = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    FileSizeBytes = table.Column<long>(type: "bigint", nullable: true),
                    CreatedUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_InboundSmsAttachments", x => x.InboundSmsAttachmentId);
                    table.ForeignKey(
                        name: "FK_InboundSmsAttachments_Images_ImageId",
                        column: x => x.ImageId,
                        principalTable: "Images",
                        principalColumn: "ImageId",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_InboundSmsAttachments_InboundSmsMessages_InboundSmsMessageId",
                        column: x => x.InboundSmsMessageId,
                        principalTable: "InboundSmsMessages",
                        principalColumn: "InboundSmsMessageId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ImageAccessRules_AccountId_ImageId_UserId",
                table: "ImageAccessRules",
                columns: new[] { "AccountId", "ImageId", "UserId" });

            migrationBuilder.CreateIndex(
                name: "IX_ImageAccessRules_GrantedByUserId",
                table: "ImageAccessRules",
                column: "GrantedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_ImageAccessRules_ImageId",
                table: "ImageAccessRules",
                column: "ImageId");

            migrationBuilder.CreateIndex(
                name: "IX_ImageAccessRules_UserId",
                table: "ImageAccessRules",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_ImageRevisions_AccountId",
                table: "ImageRevisions",
                column: "AccountId");

            migrationBuilder.CreateIndex(
                name: "IX_ImageRevisions_EditedByUserId",
                table: "ImageRevisions",
                column: "EditedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_ImageRevisions_ImageId_CreatedUtc",
                table: "ImageRevisions",
                columns: new[] { "ImageId", "CreatedUtc" },
                descending: new[] { false, true });

            migrationBuilder.CreateIndex(
                name: "IX_Images_AccountId_CompanyId_UploadedUtc",
                table: "Images",
                columns: new[] { "AccountId", "CompanyId", "UploadedUtc" },
                descending: new[] { false, false, true });

            migrationBuilder.CreateIndex(
                name: "IX_Images_AccountId_SourceType_UploadedUtc",
                table: "Images",
                columns: new[] { "AccountId", "SourceType", "UploadedUtc" },
                descending: new[] { false, false, true });

            migrationBuilder.CreateIndex(
                name: "IX_Images_AccountId_UploadedByUserId_UploadedUtc",
                table: "Images",
                columns: new[] { "AccountId", "UploadedByUserId", "UploadedUtc" },
                descending: new[] { false, false, true });

            migrationBuilder.CreateIndex(
                name: "IX_Images_CompanyId",
                table: "Images",
                column: "CompanyId");

            migrationBuilder.CreateIndex(
                name: "IX_Images_UploadedByUserId",
                table: "Images",
                column: "UploadedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_InboundEmailAttachments_ImageId",
                table: "InboundEmailAttachments",
                column: "ImageId");

            migrationBuilder.CreateIndex(
                name: "IX_InboundEmailAttachments_InboundEmailMessageId",
                table: "InboundEmailAttachments",
                column: "InboundEmailMessageId");

            migrationBuilder.CreateIndex(
                name: "IX_InboundEmailMessages_AccountId",
                table: "InboundEmailMessages",
                column: "AccountId");

            migrationBuilder.CreateIndex(
                name: "IX_InboundEmailMessages_ResolvedClientUserId",
                table: "InboundEmailMessages",
                column: "ResolvedClientUserId");

            migrationBuilder.CreateIndex(
                name: "IX_InboundEmailMessages_ResolvedCompanyId",
                table: "InboundEmailMessages",
                column: "ResolvedCompanyId");

            migrationBuilder.CreateIndex(
                name: "IX_InboundEmailMessages_SenderEmail_ReceivedUtc",
                table: "InboundEmailMessages",
                columns: new[] { "SenderEmail", "ReceivedUtc" },
                descending: new[] { false, true });

            migrationBuilder.CreateIndex(
                name: "IX_InboundSmsAttachments_ImageId",
                table: "InboundSmsAttachments",
                column: "ImageId");

            migrationBuilder.CreateIndex(
                name: "IX_InboundSmsAttachments_InboundSmsMessageId",
                table: "InboundSmsAttachments",
                column: "InboundSmsMessageId");

            migrationBuilder.CreateIndex(
                name: "IX_InboundSmsMessages_AccountId",
                table: "InboundSmsMessages",
                column: "AccountId");

            migrationBuilder.CreateIndex(
                name: "IX_InboundSmsMessages_ResolvedClientUserId",
                table: "InboundSmsMessages",
                column: "ResolvedClientUserId");

            migrationBuilder.CreateIndex(
                name: "IX_InboundSmsMessages_ResolvedCompanyId",
                table: "InboundSmsMessages",
                column: "ResolvedCompanyId");

            migrationBuilder.CreateIndex(
                name: "IX_InboundSmsMessages_SenderPhoneNumber_ReceivedUtc",
                table: "InboundSmsMessages",
                columns: new[] { "SenderPhoneNumber", "ReceivedUtc" },
                descending: new[] { false, true });

            migrationBuilder.CreateIndex(
                name: "IX_RegisteredSenderMappings_AccountId_SenderEmail",
                table: "RegisteredSenderMappings",
                columns: new[] { "AccountId", "SenderEmail" },
                unique: true,
                filter: "[IsActive] = 1 AND [SenderEmail] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_RegisteredSenderMappings_AccountId_SenderPhoneNumber",
                table: "RegisteredSenderMappings",
                columns: new[] { "AccountId", "SenderPhoneNumber" },
                unique: true,
                filter: "[IsActive] = 1 AND [SenderPhoneNumber] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_RegisteredSenderMappings_ClientUserId",
                table: "RegisteredSenderMappings",
                column: "ClientUserId");

            migrationBuilder.CreateIndex(
                name: "IX_RegisteredSenderMappings_CompanyId",
                table: "RegisteredSenderMappings",
                column: "CompanyId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ImageAccessRules");

            migrationBuilder.DropTable(
                name: "ImageRevisions");

            migrationBuilder.DropTable(
                name: "InboundEmailAttachments");

            migrationBuilder.DropTable(
                name: "InboundSmsAttachments");

            migrationBuilder.DropTable(
                name: "RegisteredSenderMappings");

            migrationBuilder.DropTable(
                name: "InboundEmailMessages");

            migrationBuilder.DropTable(
                name: "Images");

            migrationBuilder.DropTable(
                name: "InboundSmsMessages");
        }
    }
}
