using ProjectChveniTema.Enums.OrderEnums;
using ProjectChveniTema.Enums.PaymentEnums;
using ProjectChveniTema.Enums.UserEnums;

namespace ProjectChveniTema.Models;

public sealed class ListingPackageOrder : BaseEntity
{
    public Guid UserId { get; set; }
    public User User { get; set; } = null!;
    public Guid ProductId { get; set; }
    public Product Product { get; set; } = null!;
    public Guid PackageId { get; set; }
    public ListingVipPackage Package { get; set; } = null!;
    public string PackageCodeSnapshot { get; set; } = string.Empty;
    public string PackageNameSnapshot { get; set; } = string.Empty;
    public VipLevel Level { get; set; }
    public decimal Price { get; set; }
    public string Currency { get; set; } = "GEL";
    public int DurationDays { get; set; }
    public string BenefitDescriptionSnapshot { get; set; } = string.Empty;
    public string PlacementSnapshot { get; set; } = string.Empty;
    public PaymentProvider Provider { get; set; }
    public OrderStatus Status { get; set; } = OrderStatus.Pending;
    public Guid IdempotencyKey { get; set; }
    public string? ProviderReference { get; set; }
    public DateTime? PaidAt { get; set; }
    public byte[] RowVersion { get; set; } = Array.Empty<byte>();
}
