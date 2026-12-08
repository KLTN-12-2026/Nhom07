using EzCondo.BackEndServer.Data.Entities.SchemaTenant;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EzCondo.BackEndServer.Infrastructure.Configurations.SchemaTenant;

internal sealed class StaffWorkDayConfiguration()
	: EntityConfigurationBase<StaffWorkDay>("staff_work_days", "tenant")
{
	protected override void ConfigureEntity(EntityTypeBuilder<StaffWorkDay> b)
	{
		b.HasKey(x => new { x.StaffTimeSheetId, x.WorkDate });
		b.HasOne<StaffTimeSheet>().WithMany().HasForeignKey(x => x.StaffTimeSheetId);
		b.Property(x => x.WorkedDays).HasPrecision(3, 2);
		b.Property(x => x.PaidLeaveDays).HasPrecision(3, 2);
		b.Property(x => x.UnpaidLeaveDays).HasPrecision(3, 2);
		b.ToTable(t => t.HasCheckConstraint("ck_staff_work_days_fractions",
			"worked_days >= 0 AND paid_leave_days >= 0 AND unpaid_leave_days >= 0 " +
			"AND worked_days + paid_leave_days + unpaid_leave_days <= 1"));
	}
}
