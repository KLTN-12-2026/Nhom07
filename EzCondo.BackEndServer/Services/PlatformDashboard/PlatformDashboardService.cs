using System.Data;
using EzCondo.BackEndServer.Contracts.PlatformDashboard;
using EzCondo.BackEndServer.Data;
using EzCondo.BackEndServer.Data.Enums;
using Microsoft.EntityFrameworkCore;

namespace EzCondo.BackEndServer.Services.PlatformDashboard;

public sealed class PlatformDashboardService(
	ApplicationDbContext dbContext,
	TimeProvider timeProvider)
	: IPlatformDashboardService
{
	private static readonly TimeSpan VietnamOffset =
		TimeSpan.FromHours(7);

	public async Task<GetPlatformDashboardResult> GetAsync(
		PlatformDashboardQuery query,
		CancellationToken cancellationToken = default)
	{
		ArgumentNullException.ThrowIfNull(query);

		var now = timeProvider.GetUtcNow();
		var today = DateOnly.FromDateTime(
			now.ToOffset(VietnamOffset).DateTime);

		if (!TryResolvePeriod(
				query,
				today,
				out var periodFrom,
				out var periodTo,
				out var failure))
		{
			return GetPlatformDashboardResult.Failed(failure);
		}

		var periodFromUtc = ToUtc(periodFrom);
		var periodToExclusiveUtc = ToUtc(periodTo.AddDays(1));

		await using var transaction =
			await dbContext.Database.BeginTransactionAsync(
				IsolationLevel.RepeatableRead,
				cancellationToken);

		var tenantStatistics =
			await BuildTenantStatisticsAsync(
				now,
				cancellationToken);

		var revenueStatistics =
			await BuildRevenueStatisticsAsync(
				periodFromUtc,
				periodToExclusiveUtc,
				cancellationToken);

		var renewalStatistics =
			await BuildRenewalStatisticsAsync(
				periodFrom,
				periodTo,
				cancellationToken);

		var userStatistics =
			await BuildUserStatisticsAsync(
				cancellationToken);

		await transaction.CommitAsync(cancellationToken);

		var response = new PlatformDashboardResponse(
			new DashboardPeriodResponse(
				periodFrom,
				periodTo,
				now,
				"UTC+07:00",
				query.Granularity),
			tenantStatistics,
			revenueStatistics,
			renewalStatistics,
			userStatistics);

		return GetPlatformDashboardResult.Success(response);
	}

	private async Task<TenantStatisticsResponse>
		BuildTenantStatisticsAsync(
			DateTimeOffset now,
			CancellationToken cancellationToken)
	{
		var totalTenants = await dbContext.Tenants
			.AsNoTracking()
			.CountAsync(cancellationToken);

		var operationalTenants = await dbContext.Tenants
			.AsNoTracking()
			.CountAsync(
				x =>
					x.Status == TenantStatusEnum.Active ||
					(
						x.Status == TenantStatusEnum.Trial &&
						x.TrialEndsAt > now
					),
				cancellationToken);

		var statusRows = await dbContext.Tenants
			.AsNoTracking()
			.GroupBy(x => x.Status)
			.Select(group => new
			{
				Status = group.Key,
				Count = group.Count()
			})
			.ToListAsync(cancellationToken);

		var byStatus = Enum
			.GetValues<TenantStatusEnum>()
			.Select(status =>
				new TenantStatusCountResponse(
					status,
					statusRows
						.FirstOrDefault(x => x.Status == status)
						?.Count ?? 0))
			.ToList();

		return new TenantStatisticsResponse(
			totalTenants,
			operationalTenants,
			byStatus);
	}

	private async Task<RevenueStatisticsResponse>
		BuildRevenueStatisticsAsync(
			DateTimeOffset periodFromUtc,
			DateTimeOffset periodToExclusiveUtc,
			CancellationToken cancellationToken)
	{
		var rows = await dbContext.SubscriptionPaymentAllocations
			.AsNoTracking()
			.Where(x =>
				x.PaymentTransaction.Status ==
					PaymentTransactionStatus.Verified &&
				x.PaymentTransaction.OccurredAt >= periodFromUtc &&
				x.PaymentTransaction.OccurredAt < periodToExclusiveUtc)
			.Select(x => new
			{
				TransactionId = x.PaymentTransaction.Id,
				Amount = x.AmountApplied,
				Currency = x.PaymentTransaction.Currency,
				PlanId =
					x.SubscriptionPaymentAttempt
						.SubscriptionInvoice
						.Subscription
						.PlanId,
				PlanName =
					x.SubscriptionPaymentAttempt
						.SubscriptionInvoice
						.Subscription
						.Plan
						.Name
			})
			.ToListAsync(cancellationToken);

		var totalPaid = rows
			.GroupBy(x => x.Currency.Trim())
			.Select(group =>
				new MoneyResponse(
					group.Key,
					group.Sum(x => x.Amount)))
			.OrderBy(x => x.Currency)
			.ToList();

		var byPlan = rows
			.GroupBy(x => new
			{
				x.PlanId,
				x.PlanName,
				Currency = x.Currency.Trim()
			})
			.Select(group =>
				new RevenueByPlanResponse(
					group.Key.PlanId,
					group.Key.PlanName,
					group.Key.Currency,
					group.Sum(x => x.Amount)))
			.OrderBy(x => x.PlanName)
			.ThenBy(x => x.Currency)
			.ToList();

		var verifiedTransactionCount = rows
			.Select(x => x.TransactionId)
			.Distinct()
			.Count();

		return new RevenueStatisticsResponse(
			totalPaid,
			byPlan,
			verifiedTransactionCount);
	}

	private async Task<RenewalStatisticsResponse>
		BuildRenewalStatisticsAsync(
			DateOnly periodFrom,
			DateOnly periodTo,
			CancellationToken cancellationToken)
	{
		var rows = await dbContext.SubscriptionRenewalRequests
			.AsNoTracking()
			.Where(x =>
				x.CurrentEndsAtSnapshot >= periodFrom &&
				x.CurrentEndsAtSnapshot <= periodTo)
			.Select(x => new
			{
				PlanId =
					x.SelectedPlanId ??
					x.Subscription.PlanId,

				PlanName =
					x.PlanNameSnapshot ??
					x.Subscription.Plan.Name,

				x.Status
			})
			.ToListAsync(cancellationToken);

		var byPlan = rows
			.GroupBy(x => new
			{
				x.PlanId,
				x.PlanName
			})
			.Select(group =>
			{
				var renewed = group.Count(
					x => x.Status ==
						SubscriptionRenewalRequestStatus.Activated);

				var declined = group.Count(
					x => x.Status ==
						SubscriptionRenewalRequestStatus.TenantDeclined);

				var expired = group.Count(
					x => x.Status ==
						SubscriptionRenewalRequestStatus.Expired);

				var pending = group.Count(
					x =>
						x.Status !=
							SubscriptionRenewalRequestStatus.Activated &&
						x.Status !=
							SubscriptionRenewalRequestStatus.TenantDeclined &&
						x.Status !=
							SubscriptionRenewalRequestStatus.Expired);

				var completed = renewed + declined + expired;

				decimal? rate = completed == 0
					? null
					: Math.Round(
						renewed * 100m / completed,
						2);

				return new RenewalByPlanResponse(
					group.Key.PlanId,
					group.Key.PlanName,
					group.Count(),
					renewed,
					declined,
					pending,
					expired,
					rate);
			})
			.OrderBy(x => x.PlanName)
			.ToList();

		var eligible = byPlan.Sum(x => x.EligibleCount);
		var renewedTotal = byPlan.Sum(x => x.RenewedCount);
		var declinedTotal = byPlan.Sum(x => x.DeclinedCount);
		var pendingTotal = byPlan.Sum(x => x.PendingCount);
		var expiredTotal = byPlan.Sum(x => x.ExpiredCount);

		var completedTotal =
			renewedTotal +
			declinedTotal +
			expiredTotal;

		decimal? totalRate = completedTotal == 0
			? null
			: Math.Round(
				renewedTotal * 100m / completedTotal,
				2);

		return new RenewalStatisticsResponse(
			eligible,
			renewedTotal,
			declinedTotal,
			pendingTotal,
			expiredTotal,
			totalRate,
			byPlan);
	}

	private async Task<ActiveUserStatisticsResponse>
		BuildUserStatisticsAsync(
			CancellationToken cancellationToken)
	{
		var activeUsersQuery = dbContext.Users
			.AsNoTracking()
			.Where(x =>
				!x.IsDeleted &&
				x.Status == UserStatusEnum.Active);

		var activeUsers = await activeUsersQuery
			.CountAsync(cancellationToken);

		var activePlatformUsers = await activeUsersQuery
			.CountAsync(
				x => x.TenantId == null,
				cancellationToken);

		var activeTenantUsers = await activeUsersQuery
			.CountAsync(
				x => x.TenantId != null,
				cancellationToken);

		return new ActiveUserStatisticsResponse(
			activeUsers,
			activePlatformUsers,
			activeTenantUsers);
	}

	private static bool TryResolvePeriod(
		PlatformDashboardQuery query,
		DateOnly today,
		out DateOnly from,
		out DateOnly to,
		out GetPlatformDashboardFailure failure)
	{
		from = default;
		to = default;
		failure = GetPlatformDashboardFailure.None;

		if (!Enum.IsDefined(query.Granularity))
		{
			failure = GetPlatformDashboardFailure.InvalidQuery;
			return false;
		}

		if (query.From.HasValue != query.To.HasValue)
		{
			failure = GetPlatformDashboardFailure.InvalidQuery;
			return false;
		}

		if (query.From.HasValue && query.To.HasValue)
		{
			from = query.From.Value;
			to = query.To.Value;
		}
		else
		{
			switch (query.Granularity)
			{
				case DashboardGranularity.Month:
					from = new DateOnly(
						today.Year,
						today.Month,
						1);

					to = from
						.AddMonths(1)
						.AddDays(-1);
					break;

				case DashboardGranularity.Quarter:
					var firstMonth =
						((today.Month - 1) / 3) * 3 + 1;

					from = new DateOnly(
						today.Year,
						firstMonth,
						1);

					to = from
						.AddMonths(3)
						.AddDays(-1);
					break;

				case DashboardGranularity.Year:
					from = new DateOnly(
						today.Year,
						1,
						1);

					to = new DateOnly(
						today.Year,
						12,
						31);
					break;
			}
		}

		if (from > to)
		{
			failure = GetPlatformDashboardFailure.InvalidQuery;
			return false;
		}

		var numberOfDays =
			to.DayNumber - from.DayNumber + 1;

		if (numberOfDays > 366)
		{
			failure = GetPlatformDashboardFailure.PeriodTooLarge;
			return false;
		}

		return true;
	}

	private static DateTimeOffset ToUtc(DateOnly date)
	{
		var localTime = new DateTimeOffset(
			date.ToDateTime(TimeOnly.MinValue),
			VietnamOffset);

		return localTime.ToUniversalTime();
	}
}