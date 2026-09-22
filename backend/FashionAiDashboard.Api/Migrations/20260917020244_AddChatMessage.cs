using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FashionAiDashboard.Api.Migrations
{
    /// <inheritdoc />
    public partial class AddChatMessage : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "chat_message",
                schema: "app",
                columns: table => new
                {
                    id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    thread_key = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    sender_id = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    sender_name = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    recipient_key = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    text = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    sent_at = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_chat_message", x => x.id);
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "chat_message",
                schema: "app");
        }
    }
}
