using EzCondo.BackEndServer.Contracts.Authentication.Tenant;

namespace EzCondo.BackEndServer.Services.Authentication
{
	public interface ITenantPasswordChangeService
	{
		Task<ChangeTenantPasswordResponse?> ChangeAsync(
			ChangeTenantPasswordRequest request,
			CancellationToken cancellationToken = default);
	}
}
