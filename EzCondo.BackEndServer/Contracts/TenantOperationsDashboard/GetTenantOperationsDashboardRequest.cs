namespace EzCondo.BackEndServer.Contracts.TenantOperationsDashboard
{
	public sealed record GetTenantOperationsDashboardRequest(
		int? Year = null,
		int? Quarter = null);
}
