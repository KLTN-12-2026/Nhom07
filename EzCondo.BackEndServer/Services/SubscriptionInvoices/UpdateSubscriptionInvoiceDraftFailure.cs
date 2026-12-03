namespace EzCondo.BackEndServer.Services.SubscriptionInvoices
{
	public enum UpdateSubscriptionInvoiceDraftFailure
	{
		None = 0,
		InvalidIdentity,
		PlatformAdminRequired,
		InvoiceNotFound,
		InvoiceNotDraft,
		RenewalRequestNotFound,
		RenewalRequestNotReady,
		PaymentAlreadyExists,
		ConcurrencyConflict,
		PersistenceFailure
	}
}
