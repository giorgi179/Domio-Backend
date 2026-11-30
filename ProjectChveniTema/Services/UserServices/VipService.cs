using Microsoft.EntityFrameworkCore;
using ProjectChveniTema.Data;
using ProjectChveniTema.Enums.OrderEnums;
using ProjectChveniTema.Enums.UserEnums;
using ProjectChveniTema.Models;

namespace ProjectChveniTema.Services.UserServices;

public sealed class VipService(DataBase db, TimeProvider clock, ILogger<VipService> logger)
{
    /// ქმნის Pending შეკვეთას; გადახდის გვერდზე გადაყვანა ამის შემდეგ ხდება.
    public async Task<Order> CreateOrderAsync(Guid userId, VipLevel level, CancellationToken ct = default)
    {
        var perks = VipTiers.Get(level);
        if (perks.IsFree)
            throw new InvalidOperationException("Basic is free and cannot be purchased.");

        var now = clock.GetUtcNow().UtcDateTime;

        var user = await db.Users.AsNoTracking()
            .SingleOrDefaultAsync(u => u.Id == userId && u.IsActive, ct)
            ?? throw new InvalidOperationException("User not found.");

        if (level < user.GetEffectiveVipLevel(now))
            throw new InvalidOperationException("A higher VIP plan is already active.");

        var order = new Order
        {
            UserId = userId,
            Currency = VipTiers.Currency,
            Items =
            {
                new OrderItem
                {
                    VipLevel = level,
                    DurationDays = perks.DurationDays,
                    UnitPrice = perks.Price,   // ფასის ასლი ამ მომენტისთვის
                    Quantity = 1
                }
            }
        };

        db.Orders.Add(order);
        await db.SaveChangesAsync(ct);
        return order;
    }

    /// გამოიძახეთ მხოლოდ გადახდის პროვაიდერის webhook-იდან (არასოდეს კლიენტიდან).
    /// Idempotent: განმეორებითი webhook არაფერს ცვლის.
    public async Task ActivateAsync(Guid orderId, string paymentReference, CancellationToken ct = default)
    {
        await using var tx = await db.Database.BeginTransactionAsync(ct);

        var order = await db.Orders
            .Include(o => o.Items)
            .Include(o => o.User)
            .SingleOrDefaultAsync(o => o.Id == orderId, ct)
            ?? throw new InvalidOperationException("Order not found.");

        if (order.Status == OrderStatus.Paid) return;
        if (order.Status != OrderStatus.Pending)
            throw new InvalidOperationException($"Order is {order.Status}.");

        var now = clock.GetUtcNow().UtcDateTime;
        var item = order.Items.Single();
        var user = order.User;
        var current = user.GetEffectiveVipLevel(now);

        order.Status = OrderStatus.Paid;
        order.PaidAt = now;
        order.PaymentReference = paymentReference;

        if (item.VipLevel < current)
        {
            // გადახდის შემდეგ იუზერმა უფრო მაღალი გეგმა იყიდა: დონეს არ ვაქვეითებთ
            logger.LogWarning("Order {OrderId} paid for {Level} but user {UserId} already has {Current}. Needs manual refund.",
                order.Id, item.VipLevel, user.Id, current);
        }
        else
        {
            // იგივე დონე = ვადას ვაგრძელებთ; მაღალი დონე = ახალი ვადა ახლიდან
            var start = item.VipLevel == current && user.VipExpiresAt is { } exp ? exp : now;

            user.VipLevel = item.VipLevel;
            user.VipExpiresAt = start.AddDays(item.DurationDays * item.Quantity);
            user.VipUpdatedAt = now;

            logger.LogInformation("User {UserId} VIP {Old} -> {New} until {Exp}",
                user.Id, current, user.VipLevel, user.VipExpiresAt);
        }

        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
    }
}