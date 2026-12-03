using EzCondo.BackEndServer.Contracts.Authentication.Tenant;
using EzCondo.BackEndServer.Infrastructure.Authentication;
using EzCondo.BackEndServer.Services.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

[ApiController]
[Route("api/tenant/auth")]
public sealed class TenantPasswordController(
	ITenantPasswordChangeService passwordChangeService)
	: ControllerBase
{
	[HttpPost("change-password")]
	[Authorize(Policy = AuthPolicies.TenantScope)]
	[ProducesResponseType<ChangeTenantPasswordResponse>(
		StatusCodes.Status200OK)]
	[ProducesResponseType<ProblemDetails>(
		StatusCodes.Status400BadRequest)]
	public async Task<ActionResult<ChangeTenantPasswordResponse>>
		ChangePassword(
			[FromBody] ChangeTenantPasswordRequest request,
			CancellationToken cancellationToken)
	{
		var response =
			await passwordChangeService.ChangeAsync(
				request,
				cancellationToken);

		if (response is null)
		{
			return BadRequest(new ProblemDetails
			{
				Status = StatusCodes.Status400BadRequest,
				Title = "password_change_failed",
				Detail = "Mật khẩu hiện tại hoặc mật khẩu mới không hợp lệ."
			});
		}

		return Ok(response);
	}
}