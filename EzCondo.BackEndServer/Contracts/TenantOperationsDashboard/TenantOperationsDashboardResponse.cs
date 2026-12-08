namespace EzCondo.BackEndServer.Contracts.TenantOperationsDashboard
{
	public sealed record TenantOperationsDashboardResponse
	(
		Guid TenantId,
		TenantDashboardTenantResponse Tenant,
		TenantDashboardPeriodResponse Period,
		DateTimeOffset AsOf,
		TenantDashboardStaffResponse Staff,
		TenantDashboardPopulationResponse Population,
		TenantDashboardFinanceResponse Finance,
		TenantDashboardPendingActionsResponse PendingActions);

	public sealed record TenantDashboardTenantResponse(
		string Code,
		string Slug,
		string LegalName,
		string Status);

	public sealed record TenantDashboardPeriodResponse(
		int Year,
		int Quarter,
		DateOnly PeriodFrom,
		DateOnly PeriodTo);

	public sealed record TenantDashboardStaffResponse(
		int WorkingCount,
		int ManagerCount,
		int StaffCount,
		int? NewCount,
		int? ResignedCount);

	public sealed record TenantDashboardPopulationResponse
	(
		int ActiveResidentAccountCount,
		int ActiveContractCount,
		int OccupiedApartmentCount,
		int? ActualResidentCount,
		bool IsComplete);

	public sealed record TenantDashboardFinanceResponse(
		decimal? BilledAmount,
		decimal? CollectedAmount,
		decimal? OutstandingAmount,
		decimal? PayrollExpenseAmount,
		decimal? ManualExpenseAmount,
		decimal? ProfitAmount,
		bool IsComplete);

	public sealed record TenantDashboardPendingActionsResponse(
		int ReportsWaitingApproval,
		int PayrollsWaitingApproval,
		int InvoicesWaitingApproval,
		int OpenComplaints,
		int UnreadNotifications,
		int ActiveServices);
}
