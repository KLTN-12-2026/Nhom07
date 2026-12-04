namespace EzCondo.BackEndServer.Infrastructure.Email.Options;

public sealed class BrevoOptions
{
	public const string SectionName = "Email:Brevo";

	public string Endpoint { get; set; }
		= "https://api.brevo.com/v3/smtp/email";

	public string ApiKey { get; set; } = string.Empty;

	public string FromAddress { get; set; } = string.Empty;

	public string FromName { get; set; } = "EzCondo";
}
