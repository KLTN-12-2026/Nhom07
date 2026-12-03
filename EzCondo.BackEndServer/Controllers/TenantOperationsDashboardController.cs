using EzCondo.BackEndServer.Contracts.TenantOperationsDashboard;
using EzCondo.BackEndServer.Infrastructure.Authentication;
using EzCondo.BackEndServer.Services.TenantOperationsDashboard;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EzCondo.BackEndServer.Controllers
{
	[ApiController]
	[Route("api/tenant/operations-dashboard")]
	[Authorize(Policy = AuthPolicies.TenantScope)]
	public class TenantOperationsDashboardController(
		ITenantOperationsDashboardService service)
		: ControllerBase
	{
		[HttpGet]
		[Authorize(Policy = AuthPolicies.TenantOperationsDashboardRead)]
		[ProducesResponseType<TenantOperationsDashboardResponse>(StatusCodes.Status200OK)]
		public async Task<ActionResult<TenantOperationsDashboardResponse>> Get(
			[FromQuery] GetTenantOperationsDashboardRequest request,
			CancellationToken cancellationToken)
		{
			var result = await service.GetAsync(
				request,
				cancellationToken);

			if (result.IsSuccess)
			{
				return Ok(result.Value);
			}

			return result.Failure switch
			{
				GetTenantOperationsDashboardFailure.InvalidIdentity =>
					Unauthorized(),

				GetTenantOperationsDashboardFailure.InvalidRequest =>
					BadRequest(new ProblemDetails
					{
						Title = "invalid_dashboard_period",
						Detail = "Năm hoặc quý Dashboard không hợp lệ."
					}),

				GetTenantOperationsDashboardFailure.TenantNotOperational =>
					Conflict(new ProblemDetails
					{
						Title = "tenant_not_operational",
						Detail = "Chung cư hiện không hoạt động."
					}),

				GetTenantOperationsDashboardFailure.PersistenceFailure =>
					Problem(
						statusCode: StatusCodes.Status500InternalServerError,
						title: "dashboard_load_failed",
						detail: "Không thể tải Dashboard vận hành."),

				_ => Problem()
			};
		}
	}
}
