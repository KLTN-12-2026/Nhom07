using EzCondo.BackEndServer.Data.Enums;

namespace EzCondo.BackEndServer.Contracts.SubscriptionInvoices
{
	public sealed record UpdateSubscriptionInvoiceDraftResponse
	(
		Guid InvoiceId,
		string InvoiceNo,
		Guid RenewalRequestId,
		Guid TenantId,
		SubscriptionInvoiceStatus PreviousInvoiceStatus,
		SubscriptionRenewalRequestStatus RenewalStatus,
		Guid ReopenedByAdminId,
		DateTimeOffset ReopenedAt);
}
