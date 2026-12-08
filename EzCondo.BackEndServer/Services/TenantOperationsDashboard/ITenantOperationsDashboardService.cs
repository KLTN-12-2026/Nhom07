using EzCondo.BackEndServer.Contracts.TenantOperationsDashboard;

namespace EzCondo.BackEndServer.Services.TenantOperationsDashboard
{
	public interface ITenantOperationsDashboardService
	{
		Task<GetTenantOperationsDashboardResult> GetAsync(
			GetTenantOperationsDashboardRequest request,
			CancellationToken cancellationToken = default);
	}
}
