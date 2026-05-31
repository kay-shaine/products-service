using System;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Products.Infrastructure.Persistence;

#nullable disable

namespace Products.Infrastructure.Migrations
{
    [DbContext(typeof(ProductsDbContext))]
    [Migration("20260531142000_AddAdvancedAuthentication")]
    public partial class AddAdvancedAuthentication : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(name: "Email", table: "Users", maxLength: 240, nullable: false, defaultValue: "admin@products.local");
            migrationBuilder.AddColumn<int>(name: "FailedLoginAttempts", table: "Users", nullable: false, defaultValue: 0);
            migrationBuilder.AddColumn<DateTime>(name: "LastLoginAt", table: "Users", nullable: true);
            migrationBuilder.AddColumn<DateTime>(name: "LockoutEndAt", table: "Users", nullable: true);
            migrationBuilder.AddColumn<DateTime>(name: "PasswordChangedAt", table: "Users", nullable: true);
            migrationBuilder.AddColumn<DateTime>(name: "PasswordResetTokenExpiresAt", table: "Users", nullable: true);
            migrationBuilder.AddColumn<string>(name: "PasswordResetTokenHash", table: "Users", maxLength: 128, nullable: true);
            migrationBuilder.AddColumn<DateTime>(name: "PasswordResetTokenUsedAt", table: "Users", nullable: true);
            migrationBuilder.AddColumn<DateTime>(name: "RefreshTokenExpiresAt", table: "Users", nullable: true);
            migrationBuilder.AddColumn<string>(name: "RefreshTokenHash", table: "Users", maxLength: 128, nullable: true);
            migrationBuilder.AddColumn<DateTime>(name: "RefreshTokenRevokedAt", table: "Users", nullable: true);
            migrationBuilder.AddColumn<string>(name: "Role", table: "Users", maxLength: 80, nullable: false, defaultValue: "Administrator");
            migrationBuilder.AddColumn<string>(name: "SecurityStamp", table: "Users", maxLength: 64, nullable: false, defaultValue: "");

            migrationBuilder.Sql("UPDATE Users SET Email = 'admin@products.local' WHERE Email = '' OR Email IS NULL");
            migrationBuilder.Sql("UPDATE Users SET Role = 'Administrator' WHERE Role = '' OR Role IS NULL");
            if (ActiveProvider.Contains("SqlServer", StringComparison.OrdinalIgnoreCase))
            {
                migrationBuilder.Sql("UPDATE Users SET SecurityStamp = lower(replace(convert(nvarchar(36), newid()), '-', '')) WHERE SecurityStamp = '' OR SecurityStamp IS NULL");
            }
            else
            {
                migrationBuilder.Sql("UPDATE Users SET SecurityStamp = lower(hex(randomblob(16))) WHERE SecurityStamp = '' OR SecurityStamp IS NULL");
            }
            migrationBuilder.Sql("UPDATE Users SET PasswordChangedAt = CreatedAt WHERE PasswordChangedAt IS NULL");

            migrationBuilder.CreateIndex(name: "IX_Users_Email", table: "Users", column: "Email", unique: true);
            migrationBuilder.CreateIndex(name: "IX_Users_RefreshTokenHash", table: "Users", column: "RefreshTokenHash", unique: true);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(name: "IX_Users_Email", table: "Users");
            migrationBuilder.DropIndex(name: "IX_Users_RefreshTokenHash", table: "Users");
            migrationBuilder.DropColumn(name: "Email", table: "Users");
            migrationBuilder.DropColumn(name: "FailedLoginAttempts", table: "Users");
            migrationBuilder.DropColumn(name: "LastLoginAt", table: "Users");
            migrationBuilder.DropColumn(name: "LockoutEndAt", table: "Users");
            migrationBuilder.DropColumn(name: "PasswordChangedAt", table: "Users");
            migrationBuilder.DropColumn(name: "PasswordResetTokenExpiresAt", table: "Users");
            migrationBuilder.DropColumn(name: "PasswordResetTokenHash", table: "Users");
            migrationBuilder.DropColumn(name: "PasswordResetTokenUsedAt", table: "Users");
            migrationBuilder.DropColumn(name: "RefreshTokenExpiresAt", table: "Users");
            migrationBuilder.DropColumn(name: "RefreshTokenHash", table: "Users");
            migrationBuilder.DropColumn(name: "RefreshTokenRevokedAt", table: "Users");
            migrationBuilder.DropColumn(name: "Role", table: "Users");
            migrationBuilder.DropColumn(name: "SecurityStamp", table: "Users");
        }
    }
}
