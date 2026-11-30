using ProjectChveniTema.Enums.BalanceEnums;

namespace ProjectChveniTema.Models;

public class BalanceTransaction : BaseEntity
{
    public Guid UserId { get; set; }
    public User User { get; set; } = null!;
    public TransactionType Type { get; set; }
    public decimal Amount { get; set; }           // + შემოსავალი, - ხარჯი
    public decimal BalanceAfter { get; set; }
    public Guid? OrderId { get; set; }            // რომელი შეკვეთა
    public string? Note { get; set; }
}