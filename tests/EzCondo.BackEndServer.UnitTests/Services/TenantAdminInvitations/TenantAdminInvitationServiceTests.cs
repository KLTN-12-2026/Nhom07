
using System.Security.Claims;
using EzCondo.BackEndServer.Contracts.TenantAdminInvitations;
using EzCondo.BackEndServer.Infrastructure.Authentication;
using EzCondo.BackEndServer.Services.TenantAdminInvitations;
using Microsoft.AspNetCore.Http;

namespace EzCondo.BackEndServer.UnitTests.Services.TenantAdminInvitations;

public class TenantAdminInvitationServiceTests
{
    private static TenantAdminInvitationService CreateService(
        IHttpContextAccessor httpContextAccessor)
    {
        // Các dependency khác chưa được sử dụng
        // vì test dừng trước khi truy cập database.
        return new TenantAdminInvitationService(
            null!,
            null!,
            null!,
            null!,
            TimeProvider.System,
            httpContextAccessor,
            null!);
    }

    private static CreateTenantAdminInvitationRequest NewRequest()
    {
        return new CreateTenantAdminInvitationRequest
        {
            Email = "test@example.com",
            FullName = "Nguyen Van A",
            CitizenId = "123456789"
        };
    }

    [Fact]
    public async Task CreateAsync_NullRequest_ThrowsArgumentNullException()
    {
        var service = CreateService(new HttpContextAccessor());

        await Assert.ThrowsAsync<ArgumentNullException>(
            () => service.CreateAsync(Guid.NewGuid(), null!));
    }

    [Fact]
    public async Task CreateAsync_NoHttpContext_ThrowsUnauthorizedAccessException()
    {
        var service = CreateService(new HttpContextAccessor());

        await Assert.ThrowsAsync<UnauthorizedAccessException>(
            () => service.CreateAsync(Guid.NewGuid(), NewRequest()));
    }

    [Fact]
    public async Task CreateAsync_MissingSubjectClaim_ThrowsUnauthorizedAccessException()
    {
        var httpContext = new DefaultHttpContext
        {
            User = new ClaimsPrincipal(new ClaimsIdentity())
        };

        var service = CreateService(
            new HttpContextAccessor { HttpContext = httpContext });

        await Assert.ThrowsAsync<UnauthorizedAccessException>(
            () => service.CreateAsync(Guid.NewGuid(), NewRequest()));
    }

    [Fact]
    public async Task CreateAsync_InvalidSubjectClaim_ThrowsUnauthorizedAccessException()
    {
        var claims = new[]
        {
            new Claim(AppClaimTypes.Subject, "not-a-guid")
        };

        var httpContext = new DefaultHttpContext
        {
            User = new ClaimsPrincipal(
                new ClaimsIdentity(claims, "Test"))
        };

        var service = CreateService(
            new HttpContextAccessor { HttpContext = httpContext });

        await Assert.ThrowsAsync<UnauthorizedAccessException>(
            () => service.CreateAsync(Guid.NewGuid(), NewRequest()));
    }
}
