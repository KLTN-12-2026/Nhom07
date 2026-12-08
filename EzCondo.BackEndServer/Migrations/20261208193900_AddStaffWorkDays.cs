using EzCondo.BackEndServer.Data;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace EzCondo.BackEndServer.Migrations;

[DbContext(typeof(ApplicationDbContext))]
[Migration("20261208193900_AddStaffWorkDays")]
public sealed class AddStaffWorkDays : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "staff_work_days",
            schema: "tenant",
            columns: table => new
            {
                staff_time_sheet_id = table.Column<Guid>(type: "uuid", nullable: false),
                work_date = table.Column<DateOnly>(type: "date", nullable: false),
                worked_days = table.Column<decimal>(type: "numeric(3,2)", precision: 3, scale: 2, nullable: false),
                paid_leave_days = table.Column<decimal>(type: "numeric(3,2)", precision: 3, scale: 2, nullable: false),
                unpaid_leave_days = table.Column<decimal>(type: "numeric(3,2)", precision: 3, scale: 2, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_staff_work_days", x => new { x.staff_time_sheet_id, x.work_date });
                table.CheckConstraint("ck_staff_work_days_fractions",
                    "worked_days >= 0 AND paid_leave_days >= 0 AND unpaid_leave_days >= 0 " +
                    "AND worked_days + paid_leave_days + unpaid_leave_days <= 1");
                table.ForeignKey(
                    name: "FK_staff_work_days_staff_time_sheets_staff_time_sheet_id",
                    column: x => x.staff_time_sheet_id,
                    principalSchema: "tenant",
                    principalTable: "staff_time_sheets",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade);
            });
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(name: "staff_work_days", schema: "tenant");
    }
}
