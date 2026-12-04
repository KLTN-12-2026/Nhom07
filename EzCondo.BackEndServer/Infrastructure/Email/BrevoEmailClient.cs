using System.Net;
using System.Net.Http.Json;
using EzCondo.BackEndServer.Infrastructure.Email.Options;
using Microsoft.Extensions.Options;

namespace EzCondo.BackEndServer.Infrastructure.Email;

public sealed class BrevoEmailClient(
	HttpClient httpClient,
	IOptions<BrevoOptions> options)
{
	private readonly HttpClient _httpClient = httpClient;
	private readonly BrevoOptions _options = options.Value;

	public async Task SendAsync(
		BrevoEmailMessage message,
		CancellationToken cancellationToken = default)
	{
		ArgumentNullException.ThrowIfNull(message);

		using var request = new HttpRequestMessage(
			HttpMethod.Post,
			_options.Endpoint);

		request.Headers.TryAddWithoutValidation("api-key", _options.ApiKey);
		request.Headers.TryAddWithoutValidation(
			"accept",
			"application/json");

		request.Content = JsonContent.Create(new
		{
			sender = new { email = _options.FromAddress, name = _options.FromName },
			to = new[] { new { email = message.RecipientEmail, name = message.RecipientName } },
			subject = message.Subject,
			htmlContent = message.HtmlContent
		});

		using var response = await _httpClient.SendAsync(
			request,
			HttpCompletionOption.ResponseHeadersRead,
			cancellationToken);

		if (response.IsSuccessStatusCode)
		{
			return;
		}

		var responseBody = await response.Content.ReadAsStringAsync(
			cancellationToken);

		throw new BrevoApiException(
			response.StatusCode,
			responseBody);
	}
}

public sealed class BrevoApiException(
	HttpStatusCode statusCode,
	string responseBody)
	: Exception(
		$"Brevo email API returned {(int)statusCode} " +
		$"({statusCode}): {responseBody}")
{
	public HttpStatusCode StatusCode { get; } = statusCode;

	public string ResponseBody { get; } = responseBody;
}
