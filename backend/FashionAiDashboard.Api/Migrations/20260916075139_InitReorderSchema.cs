using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FashionAiDashboard.Api.Migrations
{
    /// <inheritdoc />
    public partial class InitReorderSchema : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "app");

            migrationBuilder.CreateTable(
                name: "reorder_recommendation",
                schema: "app",
                columns: table => new
                {
                    id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    sku_code = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    category_code = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    color_code = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    size = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    popularity_tier = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    stock_urgency = table.Column<double>(type: "float", nullable: false),
                    popularity_weight = table.Column<double>(type: "float", nullable: false),
                    risk_score = table.Column<double>(type: "float", nullable: false),
                    predicted_demand = table.Column<int>(type: "int", nullable: false),
                    recommended_qty = table.Column<int>(type: "int", nullable: false),
                    available_qty = table.Column<int>(type: "int", nullable: false),
                    reserved_qty = table.Column<int>(type: "int", nullable: false),
                    safety_stock = table.Column<int>(type: "int", nullable: false),
                    reorder_point = table.Column<int>(type: "int", nullable: false),
                    status = table.Column<int>(type: "int", nullable: false),
                    created_at = table.Column<DateTime>(type: "datetime2", nullable: false),
                    decided_at = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_reorder_recommendation", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "approval_decision",
                schema: "app",
                columns: table => new
                {
                    id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    reorder_recommendation_id = table.Column<int>(type: "int", nullable: false),
                    action = table.Column<int>(type: "int", nullable: false),
                    reason = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    decided_by = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    decided_at = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_approval_decision", x => x.id);
                    table.ForeignKey(
                        name: "FK_approval_decision_reorder_recommendation_reorder_recommendation_id",
                        column: x => x.reorder_recommendation_id,
                        principalSchema: "app",
                        principalTable: "reorder_recommendation",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_approval_decision_reorder_recommendation_id",
                schema: "app",
                table: "approval_decision",
                column: "reorder_recommendation_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "approval_decision",
                schema: "app");

            migrationBuilder.DropTable(
                name: "reorder_recommendation",
                schema: "app");
        }
    }
}
