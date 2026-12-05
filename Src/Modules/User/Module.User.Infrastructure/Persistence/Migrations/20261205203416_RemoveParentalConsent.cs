using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Module.User.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class RemoveParentalConsent : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ParentalConsents",
                schema: "user");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ParentalConsents",
                schema: "user",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ChildId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ParentId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ConsentTimestamp = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ConsentVersion = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    IpAddress = table.Column<string>(type: "nvarchar(45)", maxLength: 45, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ParentalConsents", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ParentalConsents_ChildProfiles_ChildId",
                        column: x => x.ChildId,
                        principalSchema: "user",
                        principalTable: "ChildProfiles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_ParentalConsents_Users_ParentId",
                        column: x => x.ParentId,
                        principalSchema: "user",
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ParentalConsents_ChildId",
                schema: "user",
                table: "ParentalConsents",
                column: "ChildId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ParentalConsents_ParentId",
                schema: "user",
                table: "ParentalConsents",
                column: "ParentId");
        }
    }
}
