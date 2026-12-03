using EzCondo.BackEndServer.Contracts.SubscriptionInvoices;

namespace EzCondo.BackEndServer.Services.SubscriptionInvoices;

public sealed record UpdateSubscriptionInvoiceDraftResult(
	UpdateSubscriptionInvoiceDraftResponse? Value,
	UpdateSubscriptionInvoiceDraftFailure Failure)
{
	public bool IsSuccess =>
		Failure == UpdateSubscriptionInvoiceDraftFailure.None &&
		Value is not null;

	public static UpdateSubscriptionInvoiceDraftResult Success(
		UpdateSubscriptionInvoiceDraftResponse value)
	{
		ArgumentNullException.ThrowIfNull(value);

		return new(
			value,
			UpdateSubscriptionInvoiceDraftFailure.None);
	}

	public static UpdateSubscriptionInvoiceDraftResult Failed(
		UpdateSubscriptionInvoiceDraftFailure failure)
	{
		if (failure == UpdateSubscriptionInvoiceDraftFailure.None)
		{
			throw new ArgumentException(
				"Failure không được là None.",
				nameof(failure));
		}

		return new(null, failure);
	}
}
