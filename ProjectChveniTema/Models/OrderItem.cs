using ProjectChveniTema.Enums.UserEnums;

namespace ProjectChveniTema.Models;

public class OrderItem : BaseEntity
{
    // რომელ VIP დონეს ყიდულობს
    public VipLevel VipLevel { get; set; }

    // რამდენი დღით (მაგ. 30)
    public int DurationDays { get; set; }

    // ფასის ასლი შეკვეთის მომენტში, ტარიფი რომ შეიცვალოს, ძველი შეკვეთები არ დაზიანდეს
    public decimal UnitPrice { get; set; }
    public int Quantity { get; set; } = 1;

    public decimal Total => UnitPrice * Quantity;

    public Guid OrderId { get; set; }
    public Order Order { get; set; } = null!;
}