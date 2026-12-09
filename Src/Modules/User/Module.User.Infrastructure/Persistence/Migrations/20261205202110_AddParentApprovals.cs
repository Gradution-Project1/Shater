using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Module.User.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddParentApprovals : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ApprovalContents",
                schema: "user",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Title = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    Version = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Content = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ApprovalContents", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "ParentApprovals",
                schema: "user",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ParentId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ContentId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ContentVersion = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Decision = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    DecidedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    IpAddress = table.Column<string>(type: "nvarchar(45)", maxLength: 45, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ParentApprovals", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ParentApprovals_ApprovalContents_ContentId",
                        column: x => x.ContentId,
                        principalSchema: "user",
                        principalTable: "ApprovalContents",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ParentApprovals_Users_ParentId",
                        column: x => x.ParentId,
                        principalSchema: "user",
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ApprovalContents_Version_IsActive",
                schema: "user",
                table: "ApprovalContents",
                columns: new[] { "Version", "IsActive" });

            migrationBuilder.CreateIndex(
                name: "IX_ParentApprovals_ContentId",
                schema: "user",
                table: "ParentApprovals",
                column: "ContentId");

            migrationBuilder.CreateIndex(
                name: "IX_ParentApprovals_ParentId",
                schema: "user",
                table: "ParentApprovals",
                column: "ParentId",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ParentApprovals",
                schema: "user");

            migrationBuilder.DropTable(
                name: "ApprovalContents",
                schema: "user");
        }
    }
}
