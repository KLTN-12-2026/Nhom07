namespace EzCondo.BackEndServer.Data.Entities.SchemaTenant;

public sealed class StaffWorkDay
{
	public Guid StaffTimeSheetId { get; set; }
	public DateOnly WorkDate { get; set; }
	public decimal WorkedDays { get; set; }
	public decimal PaidLeaveDays { get; set; }
	public decimal UnpaidLeaveDays { get; set; }
}
