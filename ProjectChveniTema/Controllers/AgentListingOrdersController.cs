using System.Data;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ProjectChveniTema.Data;
using ProjectChveniTema.Dto.ListingVip;
using ProjectChveniTema.Enums.BalanceEnums;
using ProjectChveniTema.Enums.CatEnums;
using ProjectChveniTema.Enums.OrderEnums;
using ProjectChveniTema.Enums.PaymentEnums;
using ProjectChveniTema.Enums.UserEnums;
using ProjectChveniTema.Models;

namespace ProjectChveniTema.Controllers;

[ApiController]
[Route("api/agent/listings")]
[Authorize(Roles = nameof(UserEnum.Agent))]
public sealed class AgentListingOrdersController(DataBase db) : ControllerBase
{
    [HttpPost("{listingId:guid}/orders")]
    public async Task<ActionResult<ListingPackageOrderDto>> CreateOrder(
        Guid listingId,
        CreateListingPackageOrderDto dto,
        CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out Guid userId))
            return Unauthorized();
        if (dto.PackageId == Guid.Empty || dto.IdempotencyKey == Guid.Empty)
            return BadRequest(new { message = "A packageId and non-empty idempotencyKey are required." });
        if (!Enum.IsDefined(dto.Provider))
            return BadRequest(new { message = "Choose Wallet, TBC, BOG, or Other as the provider." });
        if (!await db.Users.AnyAsync(user => user.Id == userId && user.IsActive && !user.IsDeleted,
                cancellationToken))
            return Forbid();

        var product = await db.Products.FirstOrDefaultAsync(
            item => item.Id == listingId && item.OwnerId == userId && !item.IsDeleted,
            cancellationToken);
        if (product == null)
            return NotFound(new { message = "Listing not found." });
        if (product.Status is not (ListingStatus.Draft or ListingStatus.Active))
            return Conflict(new { message = "Only draft or active listings can be ordered." });
        if (!await db.Users.AnyAsync(user => user.Id == userId && user.Phone != null
                && user.Phone.Trim() != "", cancellationToken))
            return BadRequest(new { message = "A phone number is required before listing activation." });

        var existing = await db.ListingPackageOrders.AsNoTracking()
            .FirstOrDefaultAsync(order => order.UserId == userId
                && order.IdempotencyKey == dto.IdempotencyKey, cancellationToken);
        if (existing != null)
        {
            if (existing.ProductId != listingId
                || existing.PackageId != dto.PackageId
                || existing.Provider != dto.Provider)
                return Conflict(new { message = "The idempotencyKey was already used for a different order." });
            return Ok(ToDto(existing));
        }

        var package = await db.ListingVipPackages.AsNoTracking()
            .FirstOrDefaultAsync(item => item.Id == dto.PackageId
                && item.IsActive && item.IsOrderable, cancellationToken);
        if (package == null)
            return BadRequest(new { message = "The selected package is not available." });
        if (product.Status == ListingStatus.Active && package.Level == VipLevel.Basic)
            return Conflict(new { message = "Basic is for initial listing publication, not active listings." });
        if (product.ListingVipLevel != VipLevel.Basic
            && product.ListingVipExpiresAt > DateTime.UtcNow
            && package.Level < product.ListingVipLevel)
            return Conflict(new { message = "A higher listing promotion is already active." });

        if (dto.Provider == PaymentProvider.Wallet)
        {
            var walletResult = await CreateWalletOrderAsync(
                userId, product, package, dto.IdempotencyKey, cancellationToken);
            return walletResult;
        }

        var pendingOrder = CreateOrder(userId, product, package, dto.Provider, dto.IdempotencyKey);
        db.ListingPackageOrders.Add(pendingOrder);
        await db.SaveChangesAsync(cancellationToken);
        return StatusCode(StatusCodes.Status201Created, ToDto(pendingOrder));
    }

    private async Task<ActionResult<ListingPackageOrderDto>> CreateWalletOrderAsync(
        Guid userId,
        Product product,
        ListingVipPackage package,
        Guid idempotencyKey,
        CancellationToken cancellationToken)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(
            IsolationLevel.Serializable, cancellationToken);

        var existing = await db.ListingPackageOrders.AsNoTracking()
            .FirstOrDefaultAsync(order => order.UserId == userId
                && order.IdempotencyKey == idempotencyKey, cancellationToken);
        if (existing != null)
        {
            if (existing.ProductId != product.Id
                || existing.PackageId != package.Id
                || existing.Provider != PaymentProvider.Wallet)
                return Conflict(new { message = "The idempotencyKey was already used for a different order." });
            return Ok(ToDto(existing));
        }

        var wallet = await db.Balances.FirstOrDefaultAsync(
            balance => balance.UserId == userId && !balance.IsDeleted, cancellationToken);
        if (wallet == null || wallet.Amount < package.Price)
            return BadRequest(new { message = "Insufficient wallet funds." });

        var now = DateTime.UtcNow;
        if (package.Level != VipLevel.Basic)
        {
            VipLevel currentLevel = product.ListingVipLevel != VipLevel.Basic
                && product.ListingVipExpiresAt > now
                    ? product.ListingVipLevel ?? VipLevel.Basic
                    : VipLevel.Basic;
            if (package.Level < currentLevel)
                return Conflict(new { message = "A higher listing promotion is already active." });
        }

        var order = CreateOrder(userId, product, package, PaymentProvider.Wallet, idempotencyKey);
        order.Status = OrderStatus.Paid;
        order.PaidAt = now;
        ApplyPaidPackage(product, package, now);
        wallet.Amount -= package.Price;
        wallet.UpdatedAt = now;
        db.ListingPackageOrders.Add(order);
        db.BalanceTransactions.Add(new BalanceTransaction
        {
            UserId = userId,
            Type = TransactionType.ListingPurchase,
            Amount = -package.Price,
            BalanceAfter = wallet.Amount,
            OrderId = order.Id,
            Note = $"Listing {product.Id}: {package.Code} package"
        });

        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return StatusCode(StatusCodes.Status201Created, ToDto(order));
    }

    private static ListingPackageOrder CreateOrder(
        Guid userId,
        Product product,
        ListingVipPackage package,
        PaymentProvider provider,
        Guid idempotencyKey) =>
        new()
        {
            UserId = userId,
            ProductId = product.Id,
            PackageId = package.Id,
            PackageCodeSnapshot = package.Code,
            PackageNameSnapshot = package.Name,
            Level = package.Level,
            Price = package.Price,
            Currency = package.Currency,
            DurationDays = package.DurationDays,
            BenefitDescriptionSnapshot = package.BenefitDescription,
            PlacementSnapshot = package.Placement,
            Provider = provider,
            Status = OrderStatus.Pending,
            IdempotencyKey = idempotencyKey
        };

    private static void ApplyPaidPackage(Product product, ListingVipPackage package, DateTime now)
    {
        bool newPublicationPeriod = !product.ExpiresAt.HasValue || product.ExpiresAt <= now;
        if (package.Level == VipLevel.Basic)
        {
            product.ListingVipLevel = VipLevel.Basic;
            product.ListingVipPackageCode = package.Code;
            product.ListingVipPlacement = package.Placement;
            product.ListingVipExpiresAt = null;
            product.Status = ListingStatus.Active;
            if (newPublicationPeriod || !product.PublishedAt.HasValue)
                product.PublishedAt = now;
            if (!product.ExpiresAt.HasValue || product.ExpiresAt <= now)
                product.ExpiresAt = now.AddDays(90);
        }
        else
        {
            DateTime startsAt = package.Level == product.ListingVipLevel
                && product.ListingVipExpiresAt > now
                    ? product.ListingVipExpiresAt.Value
                    : now;
            product.ListingVipLevel = package.Level;
            product.ListingVipPackageCode = package.Code;
            product.ListingVipPlacement = package.Placement;
            product.ListingVipExpiresAt = startsAt.AddDays(package.DurationDays);
            product.Status = ListingStatus.Active;
            if (newPublicationPeriod || !product.PublishedAt.HasValue)
                product.PublishedAt = now;
            if (!product.ExpiresAt.HasValue || product.ExpiresAt <= now)
                product.ExpiresAt = now.AddDays(90);
        }

        product.UpdatedAt = now;
    }

    private static ListingPackageOrderDto ToDto(ListingPackageOrder order) =>
        new(order.Id, order.ProductId, order.PackageId, order.PackageCodeSnapshot,
            order.Level, order.Price, order.Currency, order.Provider,
            order.Status.ToString(), order.CreatedAt);
}
