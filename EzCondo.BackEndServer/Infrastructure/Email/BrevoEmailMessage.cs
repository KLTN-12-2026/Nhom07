namespace EzCondo.BackEndServer.Infrastructure.Email;

public sealed record BrevoEmailMessage(
	string RecipientEmail,
	string RecipientName,
	string Subject,
	string TextContent,
	string HtmlContent);
