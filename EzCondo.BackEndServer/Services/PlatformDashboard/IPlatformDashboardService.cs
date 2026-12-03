using EzCondo.BackEndServer.Contracts.PlatformDashboard;

namespace EzCondo.BackEndServer.Services.PlatformDashboard;

public interface IPlatformDashboardService
{
	Task<GetPlatformDashboardResult> GetAsync(
		PlatformDashboardQuery query,
		CancellationToken cancellationToken = default);
}