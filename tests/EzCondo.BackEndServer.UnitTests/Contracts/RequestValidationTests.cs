
using System.ComponentModel.DataAnnotations;
using System.Text.Json;
using EzCondo.BackEndServer.Contracts.Authentication.Platform;
using EzCondo.BackEndServer.Contracts.Authentication.Tenant;
using EzCondo.BackEndServer.Contracts.Invitations;
using EzCondo.BackEndServer.Contracts.SubscriptionPlans;
using EzCondo.BackEndServer.Contracts.SubscriptionRenewals;
using EzCondo.BackEndServer.Contracts.TenantAdminInvitations;
using EzCondo.BackEndServer.Contracts.Tenants;
using EzCondo.BackEndServer.Data.Enums;
using Xunit;

namespace EzCondo.BackEndServer.UnitTests.Contracts;

public class RequestValidationTests
{
    private static List<ValidationResult> Validate(object model)
    {
        var results = new List<ValidationResult>();

        Validator.TryValidateObject(
            model,
            new ValidationContext(model),
            results,
            validateAllProperties: true);

        return results;
    }

    private static JsonElement CreateJson(string json)
    {
        using var document = JsonDocument.Parse(json);
        return document.RootElement.Clone();
    }

    // PLATFORM LOGIN REQUEST

    [Fact]
    public void PlatformLoginRequest_InvalidEmail_ReturnsValidationError()
    {
        var request = new PlatformLoginRequest(
            "invalid-email",
            "Password123");

        Assert.NotEmpty(Validate(request));
    }

    [Fact]
    public void PlatformLoginRequest_ValidData_PassesValidation()
    {
        var request = new PlatformLoginRequest(
            "admin@example.com",
            "Password123");

        Assert.Empty(Validate(request));
    }

    // TENANT LOGIN REQUEST

    [Fact]
    public void TenantLoginRequest_EmptyTenantSlug_ReturnsValidationError()
    {
        var request = new TenantLoginRequest(
            "",
            "user@example.com",
            "Password123");

        Assert.NotEmpty(Validate(request));
    }

    [Fact]
    public void TenantLoginRequest_InvalidEmail_ReturnsValidationError()
    {
        var request = new TenantLoginRequest(
            "tenant-demo",
            "invalid-email",
            "Password123");

        Assert.NotEmpty(Validate(request));
    }

    [Fact]
    public void TenantLoginRequest_ValidData_PassesValidation()
    {
        var request = new TenantLoginRequest(
            "tenant-demo",
            "user@example.com",
            "Password123");

        Assert.Empty(Validate(request));
    }

    // ACCEPT INVITATION REQUEST

    [Fact]
    public void AcceptInvitationRequest_TokenTooShort_ReturnsValidationError()
    {
        var request = new AcceptInvitationRequest
        {
            Token = "short-token",
            Password = "Password12345",
            ConfirmPassword = "Password12345"
        };

        Assert.NotEmpty(Validate(request));
    }

    [Fact]
    public void AcceptInvitationRequest_PasswordTooShort_ReturnsValidationError()
    {
        var request = new AcceptInvitationRequest
        {
            Token = "12345678901234567890",
            Password = "short",
            ConfirmPassword = "short"
        };

        Assert.NotEmpty(Validate(request));
    }

    [Fact]
    public void AcceptInvitationRequest_PasswordMismatch_ReturnsValidationError()
    {
        var request = new AcceptInvitationRequest
        {
            Token = "12345678901234567890",
            Password = "Password12345",
            ConfirmPassword = "Password54321"
        };

        Assert.NotEmpty(Validate(request));
    }

    [Fact]
    public void AcceptInvitationRequest_ValidData_PassesValidation()
    {
        var request = new AcceptInvitationRequest
        {
            Token = "12345678901234567890",
            Password = "Password12345",
            ConfirmPassword = "Password12345"
        };

        Assert.Empty(Validate(request));
    }

    // CREATE SUBSCRIPTION PLAN REQUEST

    [Fact]
    public void CreateSubscriptionPlanRequest_InvalidBillingCycle_ReturnsValidationError()
    {
        var request = new CreateSubscriptionPlanRequest
        {
            Name = "Gói cơ bản",
            BillingCycleMonths = 3,
            Price = 100000
        };

        Assert.NotEmpty(Validate(request));
    }

    [Fact]
    public void CreateSubscriptionPlanRequest_PriceHasMoreThanTwoDecimals_ReturnsValidationError()
    {
        var request = new CreateSubscriptionPlanRequest
        {
            Name = "Gói cơ bản",
            BillingCycleMonths = 12,
            Price = 100000.123m
        };

        Assert.NotEmpty(Validate(request));
    }

    [Fact]
    public void CreateSubscriptionPlanRequest_FeatureLimitsIsNotObject_ReturnsValidationError()
    {
        var request = new CreateSubscriptionPlanRequest
        {
            Name = "Gói cơ bản",
            BillingCycleMonths = 12,
            Price = 100000,
            FeatureLimits = CreateJson("[1,2,3]")
        };

        Assert.NotEmpty(Validate(request));
    }

    [Fact]
    public void CreateSubscriptionPlanRequest_ValidData_PassesValidation()
    {
        var request = new CreateSubscriptionPlanRequest
        {
            Name = "Gói cơ bản",
            BillingCycleMonths = 12,
            Price = 100000,
            FeatureLimits = CreateJson("{\"users\":10}")
        };

        Assert.Empty(Validate(request));
    }

    // GET SUBSCRIPTION PLAN TENANTS REQUEST

    [Fact]
    public void GetSubscriptionPlanTenantsRequest_PageNumberIsZero_ReturnsValidationError()
    {
        var request = new GetSubscriptionPlanTenantsRequest
        {
            PageNumber = 0,
            PageSize = 20
        };

        Assert.NotEmpty(Validate(request));
    }

    [Fact]
    public void GetSubscriptionPlanTenantsRequest_PageSizeExceedsLimit_ReturnsValidationError()
    {
        var request = new GetSubscriptionPlanTenantsRequest
        {
            PageNumber = 1,
            PageSize = 101
        };

        Assert.NotEmpty(Validate(request));
    }

    // UPDATE SUBSCRIPTION PLAN REQUEST

    [Fact]
    public void UpdateSubscriptionPlanRequest_EmptyName_ReturnsValidationError()
    {
        var request = new UpdateSubscriptionPlanRequest
        {
            Name = "",
            Price = 100000
        };

        Assert.NotEmpty(Validate(request));
    }

    [Fact]
    public void UpdateSubscriptionPlanRequest_PriceHasMoreThanTwoDecimals_ReturnsValidationError()
    {
        var request = new UpdateSubscriptionPlanRequest
        {
            Name = "Gói cơ bản",
            Price = 100000.123m
        };

        Assert.NotEmpty(Validate(request));
    }

    [Fact]
    public void UpdateSubscriptionPlanRequest_FeatureLimitsIsNotObject_ReturnsValidationError()
    {
        var request = new UpdateSubscriptionPlanRequest
        {
            Name = "Gói cơ bản",
            Price = 100000,
            FeatureLimits = CreateJson("[1,2,3]")
        };

        Assert.NotEmpty(Validate(request));
    }

    [Fact]
    public void UpdateSubscriptionPlanRequest_ValidData_PassesValidation()
    {
        var request = new UpdateSubscriptionPlanRequest
        {
            Name = "Gói cơ bản",
            Price = 100000,
            FeatureLimits = CreateJson("{\"users\":10}")
        };

        Assert.Empty(Validate(request));
    }

    // CONFIRM SUBSCRIPTION RENEWAL REQUEST

    [Fact]
    public void ConfirmSubscriptionRenewalRequest_EmptyPlanId_ReturnsValidationError()
    {
        var request = new ConfirmSubscriptionRenewalRequest
        {
            SelectedPlanId = Guid.Empty
        };

        Assert.NotEmpty(Validate(request));
    }

    [Fact]
    public void ConfirmSubscriptionRenewalRequest_ValidPlanId_PassesValidation()
    {
        var request = new ConfirmSubscriptionRenewalRequest
        {
            SelectedPlanId = Guid.NewGuid()
        };

        Assert.Empty(Validate(request));
    }

    // GET PENDING RENEWALS REQUEST

    [Fact]
    public void GetPendingRenewalsRequest_InvalidPageNumber_ReturnsValidationError()
    {
        var request = new GetPendingRenewalsRequest
        {
            PageNumber = 0,
            PageSize = 20
        };

        Assert.NotEmpty(Validate(request));
    }

    [Fact]
    public void GetPendingRenewalsRequest_PageSizeExceedsLimit_ReturnsValidationError()
    {
        var request = new GetPendingRenewalsRequest
        {
            PageNumber = 1,
            PageSize = 101
        };

        Assert.NotEmpty(Validate(request));
    }

    // CREATE TENANT ADMIN INVITATION REQUEST

    [Fact]
    public void CreateTenantAdminInvitationRequest_InvalidEmail_ReturnsValidationError()
    {
        var request = new CreateTenantAdminInvitationRequest
        {
            Email = "invalid-email",
            FullName = "Nguyen Van A"
        };

        Assert.NotEmpty(Validate(request));
    }

    [Fact]
    public void CreateTenantAdminInvitationRequest_FullNameTooShort_ReturnsValidationError()
    {
        var request = new CreateTenantAdminInvitationRequest
        {
            Email = "admin@example.com",
            FullName = "A"
        };

        Assert.NotEmpty(Validate(request));
    }

    [Fact]
    public void CreateTenantAdminInvitationRequest_CitizenIdTooLong_ReturnsValidationError()
    {
        var request = new CreateTenantAdminInvitationRequest
        {
            Email = "admin@example.com",
            FullName = "Nguyen Van A",
            CitizenId = new string('1', 51)
        };

        Assert.NotEmpty(Validate(request));
    }

    [Fact]
    public void CreateTenantAdminInvitationRequest_ValidData_PassesValidation()
    {
        var request = new CreateTenantAdminInvitationRequest
        {
            Email = "admin@example.com",
            FullName = "Nguyen Van A",
            CitizenId = "123456789"
        };

        Assert.Empty(Validate(request));
    }

    // CREATE TENANT REQUEST

    [Fact]
    public void CreateTenantRequest_TaxCodeTooShort_ReturnsValidationError()
    {
        var request = new CreateTenantRequest
        {
            LegalName = "AB",
            TaxCode = "12",
            Address = "Da Nang City",
            SubscriptionPlanId = Guid.NewGuid()
        };

        Assert.NotEmpty(Validate(request));
    }

    [Fact]
    public void CreateTenantRequest_AddressTooShort_ReturnsValidationError()
    {
        var request = new CreateTenantRequest
        {
            LegalName = "AB",
            TaxCode = "123",
            Address = "ABC",
            SubscriptionPlanId = Guid.NewGuid()
        };

        Assert.NotEmpty(Validate(request));
    }

    [Fact]
    public void CreateTenantRequest_EmptySubscriptionPlanId_ReturnsValidationError()
    {
        var request = new CreateTenantRequest
        {
            LegalName = "AB",
            TaxCode = "123",
            Address = "Da Nang City",
            SubscriptionPlanId = Guid.Empty
        };

        Assert.NotEmpty(Validate(request));
    }

    [Fact]
    public void CreateTenantRequest_ValidData_PassesValidation()
    {
        var request = new CreateTenantRequest
        {
            LegalName = "Chung cu An Binh",
            TaxCode = "123456789",
            Address = "Da Nang City",
            SubscriptionPlanId = Guid.NewGuid()
        };

        Assert.Empty(Validate(request));
    }

    // SCHEDULE TENANT SUSPENSION REQUEST

    [Fact]
    public void ScheduleTenantSuspensionRequest_UnspecifiedReasonCode_ReturnsValidationError()
    {
        var request = new ScheduleTenantSuspensionRequest
        {
            ReasonCode = TenantSuspensionReasonCode.Unspecified,
            Reason = "Ly do tam ngung hop le",
            NoticeHours = 24
        };

        Assert.NotEmpty(Validate(request));
    }

    [Fact]
    public void ScheduleTenantSuspensionRequest_ReasonTooShort_ReturnsValidationError()
    {
        var validReasonCode = Enum.GetValues<TenantSuspensionReasonCode>()
            .First(x => x != TenantSuspensionReasonCode.Unspecified);

        var request = new ScheduleTenantSuspensionRequest
        {
            ReasonCode = validReasonCode,
            Reason = "ABC",
            NoticeHours = 24
        };

        Assert.NotEmpty(Validate(request));
    }

    [Fact]
    public void ScheduleTenantSuspensionRequest_NoticeHoursBelowMinimum_ReturnsValidationError()
    {
        var validReasonCode = Enum.GetValues<TenantSuspensionReasonCode>()
            .First(x => x != TenantSuspensionReasonCode.Unspecified);

        var request = new ScheduleTenantSuspensionRequest
        {
            ReasonCode = validReasonCode,
            Reason = "Ly do tam ngung hop le",
            NoticeHours = 11
        };

        Assert.NotEmpty(Validate(request));
    }

    [Fact]
    public void ScheduleTenantSuspensionRequest_NoticeHoursAboveMaximum_ReturnsValidationError()
    {
        var validReasonCode = Enum.GetValues<TenantSuspensionReasonCode>()
            .First(x => x != TenantSuspensionReasonCode.Unspecified);

        var request = new ScheduleTenantSuspensionRequest
        {
            ReasonCode = validReasonCode,
            Reason = "Ly do tam ngung hop le",
            NoticeHours = 25
        };

        Assert.NotEmpty(Validate(request));
    }
}
