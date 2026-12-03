using EzCondo.BackEndServer.Contracts.TenantOperationsDashboard;
using EzCondo.BackEndServer.Data;
using EzCondo.BackEndServer.Data.Entities.SchemaNotification;
using EzCondo.BackEndServer.Data.Enums;
using EzCondo.BackEndServer.Services.AccountInvitations;
using EzCondo.BackEndServer.Services.ManagementReports;
using Microsoft.EntityFrameworkCore;

namespace EzCondo.BackEndServer.Services.TenantOperationsDashboard
{
	public sealed class TenantOperationsDashboardService(
		ApplicationDbContext dbcontext,
		ICurrentIdentityContext identityContext,
		TimeProvider timeProvider,
		ILogger<TenantOperationsDashboardService> logger)
		: ITenantOperationsDashboardService
	{
		public async Task<GetTenantOperationsDashboardResult> GetAsync(
			GetTenantOperationsDashboardRequest request, 
			CancellationToken cancellationToken = default)
		{
			CurrentIdentity identity;

			try
			{
				identity = identityContext.GetRequired();
			}
			catch (UnauthorizedAccessException)
			{
				return GetTenantOperationsDashboardResult.Failed(
					GetTenantOperationsDashboardFailure.InvalidIdentity);
			}

			if(identity.Scope != RoleScopeEnum.Tenant ||
				identity.TenantId is null){
				return GetTenantOperationsDashboardResult.Failed(
					GetTenantOperationsDashboardFailure.InvalidIdentity);
			}

			var today = GetBusinessToday(timeProvider.GetUtcNow());

			var year = request.Year ?? today.Year;

			var quarter = request.Quarter ??
				(((today.Month - 1) / 3) + 1);

			if(year is < 2000 or > 2100 ||
				quarter is < 1 or > 4)
			{
				return GetTenantOperationsDashboardResult.Failed(
					GetTenantOperationsDashboardFailure.InvalidRequest);
			}

			var (periodFrom, periodTo) =
				ManagementReportPeriod.ForQuarter(
					year,
					quarter);

			if (periodFrom > today)
			{
				return GetTenantOperationsDashboardResult.Failed(
					GetTenantOperationsDashboardFailure.InvalidRequest);
			}

			var tenantId = identity.TenantId.Value;

			var tenant = await dbcontext.Tenants
				.AsNoTracking()
				.SingleOrDefaultAsync(x =>
					x.Id == tenantId,
					cancellationToken);

			if(tenant is null ||
				tenant.Status is not 
				(
					TenantStatusEnum.Trial or
					TenantStatusEnum.Active
				))
			{
				return GetTenantOperationsDashboardResult.Failed(
					GetTenantOperationsDashboardFailure.TenantNotOperational);
			}

			try
			{
				var periodFromUtc = new DateTimeOffset(
					periodFrom.ToDateTime(
						TimeOnly.MinValue,
						DateTimeKind.Utc));

				var periodToExclusiveUtc = new DateTimeOffset(
					periodTo.AddDays(1).ToDateTime(
						TimeOnly.MinValue,
						DateTimeKind.Utc));

				var approvedReport = await dbcontext.TenantManagementReports
					.AsNoTracking()
					.Where(x =>
						x.TenantId == tenantId &&
						x.Year == year &&
						x.Quarter == quarter &&
						x.Status == TenantManagementReportStatusEnum.Approved)
					.OrderByDescending(x =>
						x.ApprovedAt ?? x.AsOf)
					.Select(x => new ApprovedReportSnapshot(
						x.BilledAmount,
						x.CollectedAmount,
						x.OutstandingAmount,
						x.PayrollExpenseAmount,
						x.ManualExpenseAmount,
						x.ProfitAmount,
						x.IsFinanceDataComplete,
						x.ManualActualResidentCount ?? x.ActualResidentCount,
						x.IsPopulationDataComplete,
						x.NewlyActivatedStaffCount,
						x.ResignedStaffCount ?? x.ManualResignedStaffCount))
					.FirstOrDefaultAsync(cancellationToken);

				var workingUsers = dbcontext.Users
					.AsNoTracking()
					.Where(x =>
						x.TenantId == tenantId &&
						!x.IsDeleted &&
						x.Status == UserStatusEnum.Active &&
						x.StaffStatus == StaffStatusEnum.Working);

				var workingCount = await workingUsers.CountAsync(cancellationToken);

				var managerCount = await dbcontext.UserRoles
					.AsNoTracking()
					.Where(x =>
						x.TenantId == tenantId &&
						x.Scope == RoleScopeEnum.Tenant &&
						x.RevokedAt == null &&
						!x.Role.IsDeleted &&
						x.Role.Code == DbInitializer.ManagerRoleCode &&
						x.Role.TenantId == tenantId &&
						x.User.TenantId == tenantId &&
						!x.User.IsDeleted &&
						x.User.Status == UserStatusEnum.Active &&
						x.User.Status == UserStatusEnum.Active &&
						x.User.StaffStatus == StaffStatusEnum.Working)
					.Select(x => x.UserId)
					.Distinct()
					.CountAsync(cancellationToken);

				var staffCount = await dbcontext.UserRoles
					.AsNoTracking()
					.Where(x =>
						x.TenantId == tenantId &&
						x.Scope == RoleScopeEnum.Tenant &&
						x.RevokedAt == null &&
						!x.Role.IsDeleted &&
						x.Role.Code == DbInitializer.StaffRoleCode &&
						x.User.TenantId == tenantId &&
						!x.User.IsDeleted &&
						x.User.Status == UserStatusEnum.Active &&
						x.User.StaffStatus == StaffStatusEnum.Working)
					.Select(x => x.UserId)
					.Distinct()
					.CountAsync(cancellationToken);

				var newStaffCount = await workingUsers
					.Where(x =>
						x.CreatedAt >= periodFromUtc &&
						x.CreatedAt < periodToExclusiveUtc)
					.CountAsync(cancellationToken);

				var resignedStaffCount = await dbcontext.Users
					.AsNoTracking()
					.Where(x =>
						x.TenantId == tenantId &&
						!x.IsDeleted &&
						x.StaffStatus == StaffStatusEnum.Resigned &&
						x.UpdatedAt.HasValue &&
						x.UpdatedAt.Value >= periodFromUtc &&
						x.UpdatedAt.Value < periodToExclusiveUtc)
					.CountAsync(cancellationToken);

				var residentAccountCount = await dbcontext.UserRoles
					.AsNoTracking()
					.Where(x =>
						x.TenantId == tenantId &&
						x.Scope == RoleScopeEnum.Tenant &&
						x.RevokedAt == null &&
						x.Role.TenantId == tenantId &&
						!x.Role.IsDeleted &&
						x.Role.Code == DbInitializer.ResidentRoleCode &&
						x.User.TenantId == tenantId &&
						!x.User.IsDeleted &&
						x.User.Status == UserStatusEnum.Active)
					.Select(x => x.UserId)
					.Distinct()
					.CountAsync(cancellationToken);

				var activeContractCount = await dbcontext.Contracts
					.AsNoTracking()
					.Where(x =>
						x.TenantId == tenantId &&
						!x.IsDeleted &&
						x.StartsAt <= timeProvider.GetUtcNow() &&
						x.EndsAt >= timeProvider.GetUtcNow())
					.CountAsync(cancellationToken);

				var occupiedApartmentCount = await dbcontext.Apartments
					.AsNoTracking()
					.Where(x =>
						x.TenantId == tenantId &&
						!x.IsDeleted &&
						x.OccupancyStatus == ApartmentOccupancyStatusEnum.Occupied)
					.CountAsync(cancellationToken);

				var reportsWaitingApproval = await dbcontext.TenantManagementReports
					.AsNoTracking()
					.CountAsync(x =>
						x.TenantId == tenantId &&
						x.Status == TenantManagementReportStatusEnum.Submitted,
						cancellationToken);

				var payrollsWaitingApproval = await dbcontext.Payrolls
					.AsNoTracking()
					.CountAsync(x =>
						x.TenantId == tenantId &&
						!x.IsDeleted &&
						x.Status == PayrollStatusEnum.Pending_approval,
						cancellationToken);

				var invoicesWaitingApproval = await dbcontext.Invoices
					.AsNoTracking()
					.CountAsync(x =>
						x.TenantId == tenantId &&
						!x.IsDeleted &&
						x.Status == TenantInvoiceStatus.Pending_approval,
						cancellationToken);

				var openComplaints = await dbcontext.Complaints
					.AsNoTracking()
					.CountAsync(x =>
						x.TenantId == tenantId &&
						!x.IsDeleted &&
						x.Status != ComplaintStatusEnum.Resolved &&
						x.Status != ComplaintStatusEnum.Rejected,
						cancellationToken);

				var unreadNotifications = await dbcontext.Notifications
					.AsNoTracking()
					.CountAsync(x =>
						x.TenantId == tenantId &&
						x.RecipientUserId == identity.UserId &&
						x.Scope == NotificationScope.Tenant &&
						x.ReadAt == null,
						cancellationToken);

				var activeServices = await dbcontext.Services
					.AsNoTracking()
					.CountAsync(x =>
						x.TenantId == tenantId &&
						!x.IsDeleted &&
						x.Status == ServiceStatusEnum.Active,
						cancellationToken);

				var response = new TenantOperationsDashboardResponse(
					tenant.Id,

					new TenantDashboardTenantResponse(
						tenant.Code,
						tenant.Slug,
						tenant.LegalName,
						tenant.Status.ToString()),

						new TenantDashboardPeriodResponse(
							year,
							quarter,
							periodFrom,
							periodTo),

						timeProvider.GetUtcNow(),

						new TenantDashboardStaffResponse(
							workingCount,
							managerCount,
							staffCount,
							approvedReport?.NewStaffCount ?? newStaffCount,
							approvedReport?.ResignedStaffCount ?? resignedStaffCount),

						new TenantDashboardPopulationResponse(
							residentAccountCount,
							activeContractCount,
							occupiedApartmentCount,
							approvedReport?.ActualResidentCount,
							approvedReport?.IsPopulationComplete ?? false),

						new TenantDashboardFinanceResponse(
							approvedReport?.BilledAmount,
							approvedReport?.CollectedAmount,
							approvedReport?.OutstandingAmount,
							approvedReport?.PayrollExpenseAmount,
							approvedReport?.ManualExpenseAmount,
							approvedReport?.ProfitAmount,
							approvedReport?.IsFinanceComplete ?? false),

						new TenantDashboardPendingActionsResponse(
							reportsWaitingApproval,
							payrollsWaitingApproval,
							invoicesWaitingApproval,
							openComplaints,
							unreadNotifications,
							activeServices));

				return GetTenantOperationsDashboardResult.Success(response);
			}
			catch(Exception ex)
			{
				logger.LogWarning(
					ex,
					"Không thể tải Dashboard chung cư {TenantId}.",
					tenantId);

				return GetTenantOperationsDashboardResult.Failed(
					GetTenantOperationsDashboardFailure.PersistenceFailure);
			}
		}

		private static DateOnly GetBusinessToday(DateTimeOffset now)
		{
			var timeZoneId = OperatingSystem.IsWindows()
				? "SE Asia Standard Time"
				: "Asia/Ho_Chi_Minh";

			var localNow = TimeZoneInfo.ConvertTimeBySystemTimeZoneId(
				now,
				timeZoneId);

			return DateOnly.FromDateTime(localNow.DateTime);
		}

		private sealed record ApprovedReportSnapshot(
			decimal? BilledAmount,
			decimal? CollectedAmount,
			decimal? OutstandingAmount,
			decimal? PayrollExpenseAmount,
			decimal? ManualExpenseAmount,
			decimal? ProfitAmount,
			bool IsFinanceComplete,
			int? ActualResidentCount,
			bool IsPopulationComplete,
			int? NewStaffCount,
			int? ResignedStaffCount);
	}
}
