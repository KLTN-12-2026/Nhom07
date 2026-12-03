using EzCondo.BackEndServer.Contracts.PlatformDashboard;
using EzCondo.BackEndServer.Infrastructure.Authentication;
using EzCondo.BackEndServer.Services.PlatformDashboard;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EzCondo.BackEndServer.Controllers;

[ApiController]
[Authorize(Policy = AuthPolicies.PlatformDashboardRead)]
[Route("api/platform/dashboard")]
public sealed class PlatformDashboardController(
	IPlatformDashboardService dashboardService)
	: ControllerBase
{
	[HttpGet]
	[ProducesResponseType<PlatformDashboardResponse>(
		StatusCodes.Status200OK)]
	[ProducesResponseType<ProblemDetails>(
		StatusCodes.Status400BadRequest)]
	[ProducesResponseType(StatusCodes.Status401Unauthorized)]
	[ProducesResponseType<ProblemDetails>(
		StatusCodes.Status403Forbidden)]
	public async Task<ActionResult<PlatformDashboardResponse>> Get(
		[FromQuery] PlatformDashboardQuery query,
		CancellationToken cancellationToken)
	{
		var result = await dashboardService.GetAsync(
			query,
			cancellationToken);

		if (result.IsSuccess)
		{
			return Ok(result.Value);
		}

		return result.Failure switch
		{
			GetPlatformDashboardFailure.InvalidQuery =>
				BadRequest(CreateProblem(
					StatusCodes.Status400BadRequest,
					"invalid_dashboard_query",
					"Khoảng thời gian Dashboard không hợp lệ.")),

			GetPlatformDashboardFailure.PeriodTooLarge =>
				BadRequest(CreateProblem(
					StatusCodes.Status400BadRequest,
					"dashboard_period_too_large",
					"Khoảng thời gian tối đa được phép là 366 ngày.")),

			_ => Problem(
				statusCode: StatusCodes.Status500InternalServerError,
				title: "get_platform_dashboard_failed",
				detail: "Không thể tải thống kê nền tảng.")
		};
	}

	private static ProblemDetails CreateProblem(
		int status,
		string title,
		string detail)
	{
		return new ProblemDetails
		{
			Status = status,
			Title = title,
			Detail = detail
		};
	}
}