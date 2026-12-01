
using EzCondo.BackEndServer.Contracts.Invitations;
using EzCondo.BackEndServer.Data;
using EzCondo.BackEndServer.Data.Entities.SchemaIdentity;
using EzCondo.BackEndServer.Infrastructure.Invitations;
using EzCondo.BackEndServer.Services.Invitations;
using Microsoft.AspNetCore.Identity;
using Moq;

namespace EzCondo.BackEndServer.UnitTests.Services.Invitations;

public class InvitationAcceptanceServiceTests
{
    private static InvitationAcceptanceService CreateService(
        Mock<IInvitationTokenService> tokenService)
    {
        return new InvitationAcceptanceService(
            null!,
            null!,
            tokenService.Object,
            TimeProvider.System);
    }

    [Fact]
    public async Task AcceptAsync_NullRequest_ThrowsArgumentNullException()
    {
        var tokenService = new Mock<IInvitationTokenService>();
        var service = CreateService(tokenService);

        await Assert.ThrowsAsync<ArgumentNullException>(
            () => service.AcceptAsync(null!));

        tokenService.Verify(
            x => x.ComputeHash(It.IsAny<string>()),
            Times.Never);
    }

    [Fact]
    public async Task AcceptAsync_PasswordMismatch_ReturnsPasswordRejected()
    {
        var tokenService = new Mock<IInvitationTokenService>();
        var service = CreateService(tokenService);

        var request = new AcceptInvitationRequest
        {
            Token = "valid-invitation-token-123",
            Password = "Password123456",
            ConfirmPassword = "Different123456"
        };

        var result = await service.AcceptAsync(request);

        Assert.False(result.IsSuccess);
        Assert.Equal(
            AcceptInvitationFailure.PasswordRejected,
            result.Failure);

        Assert.Contains(
            "Mật khẩu xác nhận không chính xác.",
            result.Errors);

        tokenService.Verify(
            x => x.ComputeHash(It.IsAny<string>()),
            Times.Never);
    }

    [Fact]
    public async Task AcceptAsync_InvalidToken_ReturnsInvalidToken()
    {
        var tokenService = new Mock<IInvitationTokenService>();

        tokenService
            .Setup(x => x.ComputeHash(It.IsAny<string>()))
            .Throws(new ArgumentException("Token không hợp lệ."));

        var service = CreateService(tokenService);

        var request = new AcceptInvitationRequest
        {
            Token = "invalid-invitation-token-123",
            Password = "Password123456",
            ConfirmPassword = "Password123456"
        };

        var result = await service.AcceptAsync(request);

        Assert.False(result.IsSuccess);
        Assert.Equal(
            AcceptInvitationFailure.InvalidToken,
            result.Failure);

        tokenService.Verify(
            x => x.ComputeHash("invalid-invitation-token-123"),
            Times.Once);
    }
}
