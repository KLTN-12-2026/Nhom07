namespace EzCondo.BackEndServer.Services.TenantOperationsDashboard
{
	public enum GetTenantOperationsDashboardFailure
	{
		None,
		InvalidIdentity,
		InvalidRequest,
		TenantNotOperational,
		PersistenceFailure
	}
}
