
using System.ComponentModel.DataAnnotations;

namespace EzCondo.BackEndServer.Contracts.Authentication.Platform
{
    public sealed record PlatformLoginRequest
    (
        [property: Required, EmailAddress]
        string Email,

        [property: Required]
        string Password
    );
}
