using ProjectChveniTema.Enums.UserEnums;

namespace ProjectChveniTema.Services.UserServices;

public static class VipPricing
{
    public sealed record OrderPrice(decimal Subtotal, decimal Discount, decimal Shipping, decimal Total, decimal CashbackEarned);

    public static OrderPrice Calculate(decimal subtotal, decimal baseShipping, VipLevel level)
    {
        var perks = VipTiers.Get(level);

        var discount = Math.Round(subtotal * perks.DiscountPercent / 100m, 2);
        var afterDiscount = subtotal - discount;

        var freeShipping = perks.FreeShippingThreshold is { } t && afterDiscount >= t;
        var shipping = freeShipping ? 0m : baseShipping;

        var total = afterDiscount + shipping;
        var cashback = Math.Round(afterDiscount * perks.CashbackPercent / 100m, 2);

        return new OrderPrice(subtotal, discount, shipping, total, cashback);
    }
}