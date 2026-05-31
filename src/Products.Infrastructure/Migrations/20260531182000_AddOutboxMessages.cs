using System;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Products.Infrastructure.Persistence;

#nullable disable

namespace Products.Infrastructure.Migrations
{
    [DbContext(typeof(ProductsDbContext))]
    [Migration("20260531182000_AddOutboxMessages")]
    public partial class AddOutboxMessages : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "OutboxMessages",
                columns: table => new
                {
                    Id = table.Column<Guid>(nullable: false),
                    EventType = table.Column<string>(maxLength: 160, nullable: false),
                    AggregateType = table.Column<string>(maxLength: 120, nullable: false),
                    AggregateId = table.Column<string>(maxLength: 120, nullable: false),
                    Payload = table.Column<string>(nullable: false),
                    OccurredAt = table.Column<DateTime>(nullable: false),
                    ProcessedAt = table.Column<DateTime>(nullable: true),
                    RetryCount = table.Column<int>(nullable: false),
                    LastError = table.Column<string>(maxLength: 1000, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OutboxMessages", x => x.Id);
                });

            migrationBuilder.CreateIndex(name: "IX_OutboxMessages_AggregateId", table: "OutboxMessages", column: "AggregateId");
            migrationBuilder.CreateIndex(name: "IX_OutboxMessages_EventType", table: "OutboxMessages", column: "EventType");
            migrationBuilder.CreateIndex(name: "IX_OutboxMessages_OccurredAt", table: "OutboxMessages", column: "OccurredAt");
            migrationBuilder.CreateIndex(name: "IX_OutboxMessages_ProcessedAt", table: "OutboxMessages", column: "ProcessedAt");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(name: "OutboxMessages");
        }
    }
}
