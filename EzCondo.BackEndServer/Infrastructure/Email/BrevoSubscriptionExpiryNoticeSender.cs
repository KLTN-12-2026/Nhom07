using System.Text.Encodings.Web;

namespace EzCondo.BackEndServer.Infrastructure.Email;

public sealed class BrevoSubscriptionExpiryNoticeSender(
	BrevoEmailClient emailClient)
	: ISubscriptionExpiryNoticeSender
{
	public Task SendAsync(
		SubscriptionExpiryNoticeMessage message,
		CancellationToken cancellationToken = default)
	{
		var recipientName = HtmlEncoder.Default.Encode(message.RecipientName);
		var tenantName = HtmlEncoder.Default.Encode(message.TenantName);
		var planName = HtmlEncoder.Default.Encode(message.PlanName);
		var accessExpiresAt = message.AccessExpiresAt
			.ToOffset(TimeSpan.FromHours(7));

		return emailClient.SendAsync(
			new BrevoEmailMessage(
				message.RecipientEmail,
				message.RecipientName,
				$"Thông báo hết hạn gói dịch vụ - {message.TenantName}",
				$"""
				Xin chào {message.RecipientName},

				Gói {message.PlanName} của {message.TenantName}
				sẽ hết hạn vào ngày {message.SubscriptionEndsAt:dd/MM/yyyy}.

				Theo lựa chọn không gia hạn, tenant sẽ mất quyền truy cập từ
				{accessExpiresAt:dd/MM/yyyy HH:mm} (UTC+7).

				Trân trọng,
				EzCondo
				""",
				$"""
				<html lang="vi"><body>
				<p>Xin chào {recipientName},</p>
				<p>Gói <strong>{planName}</strong> của
				<strong>{tenantName}</strong> sẽ hết hạn vào ngày
				{message.SubscriptionEndsAt:dd/MM/yyyy}.</p>
				<p>Theo lựa chọn không gia hạn, tenant sẽ mất quyền truy cập từ
				{accessExpiresAt:dd/MM/yyyy HH:mm} (UTC+7).</p>
				<p>Trân trọng,<br/>EzCondo</p>
				</body></html>
				"""),
			cancellationToken);
	}
}
