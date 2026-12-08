using EzCondo.BackEndServer.Contracts.Authentication.Platform;
using EzCondo.BackEndServer.Contracts.Authentication.Tenant;
using EzCondo.BackEndServer.Data;
using EzCondo.BackEndServer.Data.Entities.SchemaIdentity;
using EzCondo.BackEndServer.Data.Entities.SchemaPlatform;
using EzCondo.BackEndServer.Data.Enums;
using EzCondo.BackEndServer.Infrastructure.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace EzCondo.BackEndServer.Services.Authentication
{
	public sealed class AuthService(
		UserManager<User> userManager,
		SignInManager<User> signInManager,
		ApplicationDbContext dbcontext,
		IJwtTokenService jwtTokenService,
		TimeProvider timeProvider)
		: IAuthService
	{
		public async Task<PlatformLoginResult> LoginPlatformAsync(
			PlatformLoginRequest request,
			CancellationToken cancellationToken = default)
		{
			ArgumentNullException.ThrowIfNull(request);

			if (string.IsNullOrWhiteSpace(request.Email) ||
				string.IsNullOrWhiteSpace(request.Password))
			{
				return PlatformLoginResult.Failed(
					LoginFailure.InvalidCredentials);
			}

			var email = request.Email.Trim();

			var normalizedEmail =
				userManager.NormalizeEmail(email);

			var user = await dbcontext.Users
				.SingleOrDefaultAsync(
					x =>
						x.TenantId == null &&
						x.NormalizedEmail == normalizedEmail &&
						!x.IsDeleted,
					cancellationToken);

			if (user is null)
			{
				return PlatformLoginResult.Failed(LoginFailure.InvalidCredentials);
			}

			if(user.TenantId is not null || !CanSignIn(user)){
				return PlatformLoginResult.Failed(LoginFailure.AccountUnavailable);
			}

			var passwordResult =
				await signInManager.CheckPasswordSignInAsync(
					user,
					request.Password,
					lockoutOnFailure: true);

			if (passwordResult.IsLockedOut)
			{
				return PlatformLoginResult.Failed(LoginFailure.LockedOut);
			}

			if (!passwordResult.Succeeded)
			{
				return PlatformLoginResult.Failed(LoginFailure.InvalidCredentials);
			}

			var roleCodes = await dbcontext.UserRoles
				.AsNoTracking()
				.Where(x =>
					x.UserId == user.Id &&
					x.Scope == RoleScopeEnum.Platform &&
					x.TenantId == null &&
					x.RevokedAt == null &&
					x.Role.Scope == RoleScopeEnum.Platform &&
					x.Role.TenantId == null &&
					x.Role.Code == DbInitializer.PlatformAdminRoleCode &&
					!x.Role.IsDeleted)
				.Select(x => x.Role.Code)
				.Distinct()
				.OrderBy(x => x)
				.ToListAsync(cancellationToken);

			if(roleCodes.Count != 1)
			{
				return PlatformLoginResult.Failed(LoginFailure.NoActiveRole);
			}

			var accessToken = jwtTokenService.CreateAccessToken(
				user,
				RoleScopeEnum.Platform,
				roleCodes);

			return PlatformLoginResult.Success(
				new PlatformLoginResponse(
					accessToken.Token,
					"Bearer",
					accessToken.ExpiresAt,
					user.Id,
					user.Email!,
					user.FullName,
					roleCodes));
		}

		public async Task<TenantLoginDiscoveryResult> LoginTenantAsync(
			TenantLoginRequest request,
			CancellationToken cancellationToken = default)
		{
			ArgumentNullException.ThrowIfNull(request);

			if (string.IsNullOrWhiteSpace(request.Email) ||
				string.IsNullOrWhiteSpace(request.Password))
			{
				return TenantLoginDiscoveryResult.Failed(
					LoginFailure.InvalidCredentials);
			}

			var email = request.Email.Trim();

			var normalizedEmail =
				userManager.NormalizeEmail(email);

			var now = timeProvider.GetUtcNow();

			var candidates = await dbcontext.Users
				.Where(x =>
					x.TenantId != null &&
					x.NormalizedEmail == normalizedEmail &&
					!x.IsDeleted)
				.ToListAsync(cancellationToken);

			var validCandidates =
				new List<(User User, Tenant Tenant, IReadOnlyCollection<string> RoleCodes)>();

			foreach (var candidate in candidates)
			{
				if (candidate.TenantId is not Guid tenantId ||
					!CanSignIn(candidate))
				{
					continue;
				}

				var tenant = await dbcontext.Tenants
					.AsNoTracking()
					.SingleOrDefaultAsync(
						x => x.Id == tenantId,
						cancellationToken);

				if (tenant is null)
				{
					continue;
				}

				var tenantAvailable =
					tenant.Status == TenantStatusEnum.Active ||
					(
						tenant.Status == TenantStatusEnum.Trial &&
						tenant.TrialEndsAt.HasValue &&
						tenant.TrialEndsAt.Value > now
					);

				if (!tenantAvailable)
				{
					continue;
				}

				var roleCodes = await dbcontext.UserRoles
					.AsNoTracking()
					.Where(x =>
						x.UserId == candidate.Id &&
						x.Scope == RoleScopeEnum.Tenant &&
						x.TenantId == tenantId &&
						x.RevokedAt == null &&
						x.Role.Scope == RoleScopeEnum.Tenant &&
						x.Role.TenantId == tenantId &&
						!x.Role.IsDeleted)
					.Select(x => x.Role.Code)
					.Distinct()
					.OrderBy(x => x)
					.ToListAsync(cancellationToken);

				if (roleCodes.Count == 0)
				{
					continue;
				}

				// Không khóa tài khoản ở bước dò tenant.
				var passwordResult =
					await signInManager.CheckPasswordSignInAsync(
						candidate,
						request.Password,
						lockoutOnFailure: false);

				if (!passwordResult.Succeeded)
				{
					continue;
				}

				validCandidates.Add(
					(candidate, tenant, roleCodes));
			}

			if (validCandidates.Count == 0)
			{
				return TenantLoginDiscoveryResult.Failed(
					LoginFailure.InvalidCredentials);
			}

			if (validCandidates.Count == 1)
			{
				var candidate = validCandidates[0];

				var accessToken =
					jwtTokenService.CreateAccessToken(
						candidate.User,
						RoleScopeEnum.Tenant,
						candidate.RoleCodes);

				var response = new TenantAccessTokenResponse(
					accessToken.Token,
					"Bearer",
					accessToken.ExpiresAt,
					candidate.User.Id,
					candidate.User.Email!,
					candidate.User.FullName,
					candidate.Tenant.Id,
					candidate.Tenant.Slug,
					candidate.RoleCodes,
					candidate.User.FirstPasswordSetAt is null);

				return TenantLoginDiscoveryResult.Success(
					new TenantLoginDiscoveryResponse(
						TenantLoginNextStep.AccessTokenIssued,
						response,
						Array.Empty<TenantLoginOptionResponse>()));
			}

			var tenantOptions = validCandidates
				.Select(x =>
					new TenantLoginOptionResponse(
						x.Tenant.Id,
						x.Tenant.LegalName,
						x.Tenant.Slug))
				.ToArray();

			return TenantLoginDiscoveryResult.Success(
				new TenantLoginDiscoveryResponse(
					TenantLoginNextStep.SelectTenant,
					null,
					tenantOptions));
		}

		public async Task<LogoutResult> LogoutAllAsync(
			Guid userId,
			CancellationToken cancellationToken = default)
		{
			var user = await userManager.FindByIdAsync(userId.ToString());

			if (user is null || user.IsDeleted)
			{
				return LogoutResult.Failed(LogoutFailure.UserNotFound);
			}

			var updateUser = await userManager.UpdateSecurityStampAsync(user);

			if (!updateUser.Succeeded)
			{
				return LogoutResult.Failed(LogoutFailure.UpdateSecurityStampFailed);
			}

			return LogoutResult.Success();
		}

		private static bool CanSignIn(User user)
		{
			return !user.IsDeleted &&
				user.Status == UserStatusEnum.Active &&
				user.EmailConfirmed;
		}

		public async Task<TenantLoginResult> SelectTenantAsync(
			SelectTenantLoginRequest request,
			CancellationToken cancellationToken = default,
			Guid? mobileSessionId = null)
		{
			ArgumentNullException.ThrowIfNull(request);

			if (request.TenantId == Guid.Empty ||
				string.IsNullOrWhiteSpace(request.Email) ||
				string.IsNullOrWhiteSpace(request.Password))
			{
				return TenantLoginResult.Failed(
					LoginFailure.TenantSelectionInvalid);
			}

			var normalizedEmail =
				userManager.NormalizeEmail(request.Email.Trim());

			var now = timeProvider.GetUtcNow();

			var user = await dbcontext.Users
				.SingleOrDefaultAsync(
					x =>
						x.TenantId == request.TenantId &&
						x.NormalizedEmail == normalizedEmail &&
						!x.IsDeleted,
					cancellationToken);

			if (user is null || !CanSignIn(user))
			{
				return TenantLoginResult.Failed(
					LoginFailure.TenantSelectionInvalid);
			}

			var tenant = await dbcontext.Tenants
				.AsNoTracking()
				.SingleOrDefaultAsync(
					x => x.Id == request.TenantId,
					cancellationToken);

			if (tenant is null)
			{
				return TenantLoginResult.Failed(
					LoginFailure.TenantSelectionInvalid);
			}

			var tenantAvailable =
				tenant.Status == TenantStatusEnum.Active ||
				(
					tenant.Status == TenantStatusEnum.Trial &&
					tenant.TrialEndsAt.HasValue &&
					tenant.TrialEndsAt.Value > now
				);

			if (!tenantAvailable)
			{
				return TenantLoginResult.Failed(
					LoginFailure.TenantUnavailable);
			}

			var roleCodes = await dbcontext.UserRoles
				.AsNoTracking()
				.Where(x =>
					x.UserId == user.Id &&
					x.Scope == RoleScopeEnum.Tenant &&
					x.TenantId == request.TenantId &&
					x.RevokedAt == null &&
					x.Role.Scope == RoleScopeEnum.Tenant &&
					x.Role.TenantId == request.TenantId &&
					!x.Role.IsDeleted)
				.Select(x => x.Role.Code)
				.Distinct()
				.OrderBy(x => x)
				.ToListAsync(cancellationToken);

			if (roleCodes.Count == 0)
			{
				return TenantLoginResult.Failed(
					LoginFailure.NoActiveRole);
			}

			var passwordResult =
				await signInManager.CheckPasswordSignInAsync(
					user,
					request.Password,
					lockoutOnFailure: true);

			if (passwordResult.IsLockedOut)
			{
				return TenantLoginResult.Failed(
					LoginFailure.LockedOut);
			}

			if (!passwordResult.Succeeded)
			{
				return TenantLoginResult.Failed(
					LoginFailure.InvalidCredentials);
			}

			var accessToken = jwtTokenService.CreateAccessToken(
				user,
				RoleScopeEnum.Tenant,
				roleCodes,
				mobileSessionId);

			return TenantLoginResult.Success(
				new TenantAccessTokenResponse(
					accessToken.Token,
					"Bearer",
					accessToken.ExpiresAt,
					user.Id,
					user.Email!,
					user.FullName,
					tenant.Id,
					tenant.Slug,
					roleCodes,
					user.FirstPasswordSetAt is null));
		}
	}
}
