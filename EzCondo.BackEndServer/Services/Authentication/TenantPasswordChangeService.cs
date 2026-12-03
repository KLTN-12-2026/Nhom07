using EzCondo.BackEndServer.Contracts.Authentication.Tenant;
using EzCondo.BackEndServer.Data;
using EzCondo.BackEndServer.Data.Entities.SchemaIdentity;
using EzCondo.BackEndServer.Data.Enums;
using EzCondo.BackEndServer.Services.AccountInvitations;
using Microsoft.AspNetCore.Identity;

namespace EzCondo.BackEndServer.Services.Authentication;

public sealed class TenantPasswordChangeService(
	UserManager<User> userManager,
	ICurrentIdentityContext identityContext,
	TimeProvider timeProvider,
	ApplicationDbContext dbContext)
	: ITenantPasswordChangeService
{
	public async Task<ChangeTenantPasswordResponse?> ChangeAsync(
		ChangeTenantPasswordRequest request,
		CancellationToken cancellationToken = default)
	{
		ArgumentNullException.ThrowIfNull(request);

		var identity = identityContext.GetRequired();

		if (identity.Scope != RoleScopeEnum.Tenant)
		{
			return null;
		}

		var user = await userManager.FindByIdAsync(
			identity.UserId.ToString());

		if (user is null ||
			user.IsDeleted ||
			user.Status != UserStatusEnum.Active)
		{
			return null;
		}

		if (!string.Equals(
				request.NewPassword,
				request.ConfirmPassword,
				StringComparison.Ordinal))
		{
			return null;
		}

		if (identity.TenantId != user.TenantId)
		{
			return null;
		}

		await using var transaction =
	await dbContext.Database.BeginTransactionAsync(
		cancellationToken);

		try
		{
			var result =
				await userManager.ChangePasswordAsync(
					user,
					request.CurrentPassword,
					request.NewPassword);

			if (!result.Succeeded)
			{
				await transaction.RollbackAsync(
					CancellationToken.None);

				return null;
			}

			var changedAt = timeProvider.GetUtcNow();

			user.FirstPasswordSetAt ??= changedAt;

			var updateResult =
				await userManager.UpdateAsync(user);

			if (!updateResult.Succeeded)
			{
				await transaction.RollbackAsync(
					CancellationToken.None);

				return null;
			}

			await transaction.CommitAsync(
				cancellationToken);

			return new ChangeTenantPasswordResponse(
				changedAt,
				RequiresPasswordChange: false);
		}
		catch
		{
			await transaction.RollbackAsync(
				CancellationToken.None);

			throw;
		}
	}
}