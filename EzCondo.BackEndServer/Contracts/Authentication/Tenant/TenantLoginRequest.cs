
using System.ComponentModel.DataAnnotations;

namespace EzCondo.BackEndServer.Contracts.Authentication.Tenant
{
    public sealed record TenantLoginRequest
    (
        [property: Required]
        string TenantSlug,

        [property: Required, EmailAddress]
        string Email,

        [property: Required]
        string Password
    );
}
