using EzCondo.BackEndServer.Data.Entities.SchemaIdentity;
using EzCondo.BackEndServer.Data.Entities.SchemaPlatform;

namespace EzCondo.BackEndServer.Data.Entities.SchemaTenant;

public sealed class Contract : IAuditableEntity, ISoftDeletableEntity
{
	public Guid Id { get; set; }

	public string ContractNo { get; set; } = null!;

	public string? ContractUrl { get; set; }

	public string StorageKey { get; set; } = string.Empty;

	public string OriginalFileName { get; set; } = string.Empty;

	public string ContentType { get; set; } = string.Empty;

	public long FileSizeBytes { get; set; }

	public string Sha256Hash { get; set; } = string.Empty;

	public DateTimeOffset StartsAt { get; set; }

	public DateTimeOffset EndsAt { get; set; }

	public Guid TenantId { get; set; }

	public Guid ApartmentId { get; set; }

	public Guid? ResidentId { get; set; }

	public Guid ImportedBy { get; set; }

	public DateTimeOffset CreatedAt { get; set; }

	public DateTimeOffset? UpdatedAt { get; set; }

	public bool IsDeleted { get; set; }

	public DateTimeOffset? DeletedAt { get; set; }

	public Tenant Tenant { get; set; } = null!;

	public Apartment Apartment { get; set; } = null!;

	public User? Resident { get; set; }

	public User StaffImported { get; set; } = null!;
}