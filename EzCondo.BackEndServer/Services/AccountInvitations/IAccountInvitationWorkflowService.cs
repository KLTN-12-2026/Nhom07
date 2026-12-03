using EzCondo.BackEndServer.Contracts.AccountInvitations;
using EzCondo.BackEndServer.Contracts.Managers;
using EzCondo.BackEndServer.Contracts.Staff;

namespace EzCondo.BackEndServer.Services.AccountInvitations
{
	public interface IAccountInvitationWorkflowService
	{
		Task<CreateAccountInvitationResult> CreateTenantAdminAsync(
			Guid tenantId,
			CreateAccountInvitationRequest request,
			CancellationToken cancellationToken = default);

		Task<CreateAccountInvitationResult> CreateResidentAsync(
			Guid apartmentId,
			CreateAccountInvitationRequest request,
			CancellationToken cancellationToken = default);

		Task<ManagerProfileResult> CreateManagerAsync(
			CreateManagerProfileRequest request,
			CancellationToken cancellationToken = default);

		Task<ResendManagerInvitationEmailResult> ResendManagerInvitationEmailAsync(
		CancellationToken cancellationToken = default);

		Task<StaffProfileResult> CreateStaffAsync(
			CreateStaffProfileRequest request,
			CancellationToken cancellationToken = default);

		Task<ResendStaffInvitationEmailResult> ResendStaffInvitationEmailAsync(
			Guid staffId,
			CancellationToken cancellationToken = default);
	}
}
