using ProjectChveniTema.Enums.OrderEnums;

namespace ProjectChveniTema.Models;

public class Order : BaseEntity
{
    public OrderStatus Status { get; set; } = OrderStatus.Pending;
    public string Currency { get; set; } = "GEL";
    public DateTime? PaidAt { get; set; }

    // გადახდის პროვაიდერის ტრანზაქციის ID (BOG, TBC, Stripe და ა.შ.)
    public string? PaymentReference { get; set; }

    public Guid UserId { get; set; }
    public User User { get; set; } = null!;

    public ICollection<OrderItem> Items { get; set; } = new List<OrderItem>();
    public byte[] RowVersion { get; set; } = Array.Empty<byte>();

    public decimal TotalAmount => Items.Sum(i => i.Total);
}