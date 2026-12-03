using EzCondo.BackEndServer.Data.Enums;

namespace EzCondo.BackEndServer.Contracts.PlatformDashboard;

public sealed record PlatformDashboardResponse(
	DashboardPeriodResponse Period,
	TenantStatisticsResponse Tenants,
	RevenueStatisticsResponse Revenue,
	RenewalStatisticsResponse Renewals,
	ActiveUserStatisticsResponse Users);

public sealed record DashboardPeriodResponse(
	DateOnly From,
	DateOnly To,
	DateTimeOffset AsOf,
	string TimeZone,
	DashboardGranularity Granularity);

public sealed record TenantStatisticsResponse(
	int TotalTenants,
	int OperationalTenants,
	IReadOnlyList<TenantStatusCountResponse> ByStatus);

public sealed record TenantStatusCountResponse(
	TenantStatusEnum Status,
	int Count);

public sealed record RevenueStatisticsResponse(
	IReadOnlyList<MoneyResponse> TotalPaid,
	IReadOnlyList<RevenueByPlanResponse> ByPlan,
	int VerifiedTransactionCount);

public sealed record MoneyResponse(
	string Currency,
	decimal Amount);

public sealed record RevenueByPlanResponse(
	Guid PlanId,
	string PlanName,
	string Currency,
	decimal Amount);

public sealed record RenewalStatisticsResponse(
	int EligibleCount,
	int RenewedCount,
	int DeclinedCount,
	int PendingCount,
	int ExpiredCount,
	decimal? RenewalRatePercent,
	IReadOnlyList<RenewalByPlanResponse> ByPlan);

public sealed record RenewalByPlanResponse(
	Guid PlanId,
	string PlanName,
	int EligibleCount,
	int RenewedCount,
	int DeclinedCount,
	int PendingCount,
	int ExpiredCount,
	decimal? RenewalRatePercent);

public sealed record ActiveUserStatisticsResponse(
	int ActiveUsers,
	int ActivePlatformUsers,
	int ActiveTenantUsers);