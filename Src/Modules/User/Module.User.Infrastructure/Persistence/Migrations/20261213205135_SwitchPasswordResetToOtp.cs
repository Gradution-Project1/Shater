using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Module.User.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class SwitchPasswordResetToOtp : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_PasswordResetTokens_TokenHash",
                schema: "user",
                table: "PasswordResetTokens");

            migrationBuilder.DropIndex(
                name: "IX_PasswordResetTokens_UserId",
                schema: "user",
                table: "PasswordResetTokens");

            migrationBuilder.AddColumn<int>(
                name: "FailedAttempts",
                schema: "user",
                table: "PasswordResetTokens",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<DateTime>(
                name: "ResetSessionExpiresAt",
                schema: "user",
                table: "PasswordResetTokens",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ResetSessionTokenHash",
                schema: "user",
                table: "PasswordResetTokens",
                type: "nvarchar(128)",
                maxLength: 128,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "VerifiedAt",
                schema: "user",
                table: "PasswordResetTokens",
                type: "datetime2",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_PasswordResetTokens_ResetSessionTokenHash",
                schema: "user",
                table: "PasswordResetTokens",
                column: "ResetSessionTokenHash",
                unique: true,
                filter: "[ResetSessionTokenHash] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_PasswordResetTokens_UserId_UsedAt",
                schema: "user",
                table: "PasswordResetTokens",
                columns: new[] { "UserId", "UsedAt" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_PasswordResetTokens_ResetSessionTokenHash",
                schema: "user",
                table: "PasswordResetTokens");

            migrationBuilder.DropIndex(
                name: "IX_PasswordResetTokens_UserId_UsedAt",
                schema: "user",
                table: "PasswordResetTokens");

            migrationBuilder.DropColumn(
                name: "FailedAttempts",
                schema: "user",
                table: "PasswordResetTokens");

            migrationBuilder.DropColumn(
                name: "ResetSessionExpiresAt",
                schema: "user",
                table: "PasswordResetTokens");

            migrationBuilder.DropColumn(
                name: "ResetSessionTokenHash",
                schema: "user",
                table: "PasswordResetTokens");

            migrationBuilder.DropColumn(
                name: "VerifiedAt",
                schema: "user",
                table: "PasswordResetTokens");

            migrationBuilder.CreateIndex(
                name: "IX_PasswordResetTokens_TokenHash",
                schema: "user",
                table: "PasswordResetTokens",
                column: "TokenHash",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PasswordResetTokens_UserId",
                schema: "user",
                table: "PasswordResetTokens",
                column: "UserId");
        }
    }
}
