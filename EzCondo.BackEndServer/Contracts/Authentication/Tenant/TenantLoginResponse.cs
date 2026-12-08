public sealed record TenantAccessTokenResponse
(
	string AccessToken,
	string TokenType,
	DateTimeOffset ExpiresAt,
	Guid UserId,
	string Email,
	string FullName,
	Guid TenantId,
	string TenantSlug,
	IReadOnlyCollection<string> RoleCodes,
	bool RequiresPasswordChange
);

public sealed record TenantLoginOptionResponse
(
	Guid TenantId,
	string TenantName,
	string TenantSlug
);

public enum TenantLoginNextStep
{
	AccessTokenIssued = 0,
	SelectTenant = 1
}

public sealed record TenantLoginDiscoveryResponse
(
	TenantLoginNextStep NextStep,
	TenantAccessTokenResponse? AccessToken,
	IReadOnlyCollection<TenantLoginOptionResponse> Tenants
);