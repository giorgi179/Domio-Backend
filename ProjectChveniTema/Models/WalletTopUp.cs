using ProjectChveniTema.Enums.OrderEnums;
using ProjectChveniTema.Enums.PaymentEnums;

namespace ProjectChveniTema.Models;

public sealed class WalletTopUp : BaseEntity
{
    public Guid UserId { get; set; }
    public User User { get; set; } = null!;
    public decimal Amount { get; set; }
    public string Currency { get; set; } = "GEL";
    public PaymentProvider Provider { get; set; }
    public OrderStatus Status { get; set; } = OrderStatus.Pending;
    public Guid IdempotencyKey { get; set; }
    public string? ProviderReference { get; set; }
    public DateTime? PaidAt { get; set; }
}
