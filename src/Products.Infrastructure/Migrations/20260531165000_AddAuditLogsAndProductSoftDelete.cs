using System;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Products.Infrastructure.Persistence;

#nullable disable

namespace Products.Infrastructure.Migrations
{
    [DbContext(typeof(ProductsDbContext))]
    [Migration("20260531165000_AddAuditLogsAndProductSoftDelete")]
    public partial class AddAuditLogsAndProductSoftDelete : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "DeletedAt",
                table: "Products",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "DeletedBy",
                table: "Products",
                maxLength: 120,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsDeleted",
                table: "Products",
                nullable: false,
                defaultValue: false);

            migrationBuilder.CreateTable(
                name: "AuditLogs",
                columns: table => new
                {
                    Id = table.Column<Guid>(nullable: false),
                    EventType = table.Column<string>(maxLength: 120, nullable: false),
                    EntityName = table.Column<string>(maxLength: 120, nullable: false),
                    EntityId = table.Column<string>(maxLength: 120, nullable: true),
                    Actor = table.Column<string>(maxLength: 120, nullable: true),
                    Summary = table.Column<string>(maxLength: 1000, nullable: true),
                    IpAddress = table.Column<string>(maxLength: 80, nullable: true),
                    CreatedAt = table.Column<DateTime>(nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AuditLogs", x => x.Id);
                });

            migrationBuilder.CreateIndex(name: "IX_Products_IsDeleted", table: "Products", column: "IsDeleted");
            migrationBuilder.CreateIndex(name: "IX_AuditLogs_Actor", table: "AuditLogs", column: "Actor");
            migrationBuilder.CreateIndex(name: "IX_AuditLogs_CreatedAt", table: "AuditLogs", column: "CreatedAt");
            migrationBuilder.CreateIndex(name: "IX_AuditLogs_EntityName", table: "AuditLogs", column: "EntityName");
            migrationBuilder.CreateIndex(name: "IX_AuditLogs_EventType", table: "AuditLogs", column: "EventType");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(name: "AuditLogs");
            migrationBuilder.DropIndex(name: "IX_Products_IsDeleted", table: "Products");
            migrationBuilder.DropColumn(name: "DeletedAt", table: "Products");
            migrationBuilder.DropColumn(name: "DeletedBy", table: "Products");
            migrationBuilder.DropColumn(name: "IsDeleted", table: "Products");
        }
    }
}
