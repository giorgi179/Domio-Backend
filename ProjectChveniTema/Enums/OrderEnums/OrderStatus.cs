namespace ProjectChveniTema.Enums.OrderEnums;

public enum OrderStatus
{
    Pending = 0,     // შეიქმნა, ელოდება გადახდას
    Paid = 1,        // გადახდილია, VIP გააქტიურდა
    Failed = 2,
    Cancelled = 3,
    Refunded = 4
}
