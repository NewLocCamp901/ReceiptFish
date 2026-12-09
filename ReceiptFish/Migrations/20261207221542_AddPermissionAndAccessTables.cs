using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ReceiptFish.Web.Migrations
{
    /// <inheritdoc />
    public partial class AddPermissionAndAccessTables : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "AccountantClientAccess",
                columns: table => new
                {
                    AccountantClientAccessId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    AccountId = table.Column<long>(type: "bigint", nullable: false),
                    AccountantUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    ClientUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    CreatedUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AccountantClientAccess", x => x.AccountantClientAccessId);
                    table.ForeignKey(
                        name: "FK_AccountantClientAccess_Accounts_AccountId",
                        column: x => x.AccountId,
                        principalTable: "Accounts",
                        principalColumn: "AccountId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_AccountantClientAccess_AspNetUsers_AccountantUserId",
                        column: x => x.AccountantUserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_AccountantClientAccess_AspNetUsers_ClientUserId",
                        column: x => x.ClientUserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ClientCompanyMembership",
                columns: table => new
                {
                    ClientCompanyMembershipId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    AccountId = table.Column<long>(type: "bigint", nullable: false),
                    ClientUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    CompanyId = table.Column<long>(type: "bigint", nullable: false),
                    CreatedUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ClientCompanyMembership", x => x.ClientCompanyMembershipId);
                    table.ForeignKey(
                        name: "FK_ClientCompanyMembership_Accounts_AccountId",
                        column: x => x.AccountId,
                        principalTable: "Accounts",
                        principalColumn: "AccountId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ClientCompanyMembership_AspNetUsers_ClientUserId",
                        column: x => x.ClientUserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ClientCompanyMembership_Companies_CompanyId",
                        column: x => x.CompanyId,
                        principalTable: "Companies",
                        principalColumn: "CompanyId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "UserPermissionScopes",
                columns: table => new
                {
                    UserPermissionScopeId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    AccountId = table.Column<long>(type: "bigint", nullable: false),
                    UserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    ScopeType = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    ScopeCompanyId = table.Column<long>(type: "bigint", nullable: true),
                    ScopeClientUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                    IsAdministrator = table.Column<bool>(type: "bit", nullable: false),
                    CanRead = table.Column<bool>(type: "bit", nullable: false),
                    CanWrite = table.Column<bool>(type: "bit", nullable: false),
                    CanDelete = table.Column<bool>(type: "bit", nullable: false),
                    CreatedUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UserPermissionScopes", x => x.UserPermissionScopeId);
                    table.CheckConstraint("CK_UserPermissionScopes_ScopeFields", "([ScopeType] = N'Company' AND [ScopeCompanyId] IS NOT NULL AND [ScopeClientUserId] IS NULL) OR ([ScopeType] = N'Client' AND [ScopeClientUserId] IS NOT NULL)");
                    table.ForeignKey(
                        name: "FK_UserPermissionScopes_Accounts_AccountId",
                        column: x => x.AccountId,
                        principalTable: "Accounts",
                        principalColumn: "AccountId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_UserPermissionScopes_AspNetUsers_ScopeClientUserId",
                        column: x => x.ScopeClientUserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_UserPermissionScopes_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_UserPermissionScopes_Companies_ScopeCompanyId",
                        column: x => x.ScopeCompanyId,
                        principalTable: "Companies",
                        principalColumn: "CompanyId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AccountantClientAccess_AccountantUserId",
                table: "AccountantClientAccess",
                column: "AccountantUserId");

            migrationBuilder.CreateIndex(
                name: "IX_AccountantClientAccess_AccountId_AccountantUserId_ClientUserId",
                table: "AccountantClientAccess",
                columns: new[] { "AccountId", "AccountantUserId", "ClientUserId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_AccountantClientAccess_ClientUserId",
                table: "AccountantClientAccess",
                column: "ClientUserId");

            migrationBuilder.CreateIndex(
                name: "IX_ClientCompanyMembership_AccountId_CompanyId_ClientUserId",
                table: "ClientCompanyMembership",
                columns: new[] { "AccountId", "CompanyId", "ClientUserId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ClientCompanyMembership_ClientUserId",
                table: "ClientCompanyMembership",
                column: "ClientUserId");

            migrationBuilder.CreateIndex(
                name: "IX_ClientCompanyMembership_CompanyId",
                table: "ClientCompanyMembership",
                column: "CompanyId");

            migrationBuilder.CreateIndex(
                name: "IX_UserPermissionScopes_AccountId_UserId_ScopeType_ScopeCompanyId_ScopeClientUserId",
                table: "UserPermissionScopes",
                columns: new[] { "AccountId", "UserId", "ScopeType", "ScopeCompanyId", "ScopeClientUserId" });

            migrationBuilder.CreateIndex(
                name: "IX_UserPermissionScopes_ScopeClientUserId",
                table: "UserPermissionScopes",
                column: "ScopeClientUserId");

            migrationBuilder.CreateIndex(
                name: "IX_UserPermissionScopes_ScopeCompanyId",
                table: "UserPermissionScopes",
                column: "ScopeCompanyId");

            migrationBuilder.CreateIndex(
                name: "IX_UserPermissionScopes_UserId",
                table: "UserPermissionScopes",
                column: "UserId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AccountantClientAccess");

            migrationBuilder.DropTable(
                name: "ClientCompanyMembership");

            migrationBuilder.DropTable(
                name: "UserPermissionScopes");
        }
    }
}
