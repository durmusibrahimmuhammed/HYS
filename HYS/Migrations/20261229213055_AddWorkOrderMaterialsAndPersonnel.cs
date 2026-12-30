using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HYS.Migrations
{
    /// <inheritdoc />
    public partial class AddWorkOrderMaterialsAndPersonnel : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "MaterialIssueTiming",
                table: "WorkOrders",
                type: "int",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.AddColumn<bool>(
                name: "IsClosed",
                table: "WorkOrderDefinitions",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "IsActive",
                table: "StockMovements",
                type: "bit",
                nullable: false,
                defaultValue: true);

            migrationBuilder.CreateTable(
                name: "Personnel",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    PdksNumber = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: true),
                    NationalId = table.Column<string>(type: "nvarchar(11)", maxLength: 11, nullable: true),
                    Name = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    WorkStyle = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    PayType = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: true),
                    Project = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: true),
                    Section = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: true),
                    Department = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    GroupName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    JobTitle = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    WeekOffDays = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    EmploymentStartDate = table.Column<DateTime>(type: "datetime2", nullable: true),
                    EmploymentEndDate = table.Column<DateTime>(type: "datetime2", nullable: true),
                    WeekdayStartTime = table.Column<TimeSpan>(type: "time", nullable: true),
                    WeekdayEndTime = table.Column<TimeSpan>(type: "time", nullable: true),
                    SaturdayStartTime = table.Column<TimeSpan>(type: "time", nullable: true),
                    SaturdayEndTime = table.Column<TimeSpan>(type: "time", nullable: true),
                    GrossMonthlySalary = table.Column<decimal>(type: "decimal(18,2)", nullable: true),
                    GrossDailyPay = table.Column<decimal>(type: "decimal(18,2)", nullable: true),
                    NetMonthlySalary = table.Column<decimal>(type: "decimal(18,2)", nullable: true),
                    NetDailyPay = table.Column<decimal>(type: "decimal(18,2)", nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Personnel", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "WorkOrderMaterialIssuePolicies",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false),
                    Timing = table.Column<int>(type: "int", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_WorkOrderMaterialIssuePolicies", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "WorkOrderMaterialLines",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    WorkOrderId = table.Column<int>(type: "int", nullable: false),
                    ItemId = table.Column<int>(type: "int", nullable: false),
                    WarehouseId = table.Column<int>(type: "int", nullable: false),
                    Quantity = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    UnitPrice = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    Description = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ItemMovementId = table.Column<int>(type: "int", nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_WorkOrderMaterialLines", x => x.Id);
                    table.ForeignKey(
                        name: "FK_WorkOrderMaterialLines_Items_ItemId",
                        column: x => x.ItemId,
                        principalTable: "Items",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_WorkOrderMaterialLines_StockMovements_ItemMovementId",
                        column: x => x.ItemMovementId,
                        principalTable: "StockMovements",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_WorkOrderMaterialLines_Warehouses_WarehouseId",
                        column: x => x.WarehouseId,
                        principalTable: "Warehouses",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_WorkOrderMaterialLines_WorkOrders_WorkOrderId",
                        column: x => x.WorkOrderId,
                        principalTable: "WorkOrders",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "WorkOrderPersonnelLines",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    WorkOrderId = table.Column<int>(type: "int", nullable: false),
                    PersonnelId = table.Column<int>(type: "int", nullable: false),
                    HoursWorked = table.Column<decimal>(type: "decimal(8,2)", nullable: true),
                    Description = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_WorkOrderPersonnelLines", x => x.Id);
                    table.ForeignKey(
                        name: "FK_WorkOrderPersonnelLines_Personnel_PersonnelId",
                        column: x => x.PersonnelId,
                        principalTable: "Personnel",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_WorkOrderPersonnelLines_WorkOrders_WorkOrderId",
                        column: x => x.WorkOrderId,
                        principalTable: "WorkOrders",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Personnel_PdksNumber",
                table: "Personnel",
                column: "PdksNumber",
                unique: true,
                filter: "[PdksNumber] IS NOT NULL AND [PdksNumber] <> ''");

            migrationBuilder.CreateIndex(
                name: "IX_WorkOrderMaterialLines_ItemId",
                table: "WorkOrderMaterialLines",
                column: "ItemId");

            migrationBuilder.CreateIndex(
                name: "IX_WorkOrderMaterialLines_ItemMovementId",
                table: "WorkOrderMaterialLines",
                column: "ItemMovementId",
                unique: true,
                filter: "[ItemMovementId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_WorkOrderMaterialLines_WarehouseId",
                table: "WorkOrderMaterialLines",
                column: "WarehouseId");

            migrationBuilder.CreateIndex(
                name: "IX_WorkOrderMaterialLines_WorkOrderId",
                table: "WorkOrderMaterialLines",
                column: "WorkOrderId");

            migrationBuilder.CreateIndex(
                name: "IX_WorkOrderPersonnelLines_PersonnelId",
                table: "WorkOrderPersonnelLines",
                column: "PersonnelId");

            migrationBuilder.CreateIndex(
                name: "IX_WorkOrderPersonnelLines_WorkOrderId_PersonnelId",
                table: "WorkOrderPersonnelLines",
                columns: new[] { "WorkOrderId", "PersonnelId" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "WorkOrderMaterialIssuePolicies");

            migrationBuilder.DropTable(
                name: "WorkOrderMaterialLines");

            migrationBuilder.DropTable(
                name: "WorkOrderPersonnelLines");

            migrationBuilder.DropTable(
                name: "Personnel");

            migrationBuilder.DropColumn(
                name: "MaterialIssueTiming",
                table: "WorkOrders");

            migrationBuilder.DropColumn(
                name: "IsClosed",
                table: "WorkOrderDefinitions");

            migrationBuilder.DropColumn(
                name: "IsActive",
                table: "StockMovements");
        }
    }
}
