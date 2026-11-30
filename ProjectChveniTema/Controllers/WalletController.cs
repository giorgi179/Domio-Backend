using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ProjectChveniTema.Data;
using ProjectChveniTema.Dto.ListingVip;
using ProjectChveniTema.Enums.OrderEnums;
using ProjectChveniTema.Enums.PaymentEnums;
using ProjectChveniTema.Enums.UserEnums;
using ProjectChveniTema.Models;

namespace ProjectChveniTema.Controllers;

[ApiController]
[Route("api/wallet")]
[Authorize(Roles = nameof(UserEnum.Agent))]
public sealed class WalletController(DataBase db) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<WalletBalanceDto>> GetBalance(CancellationToken cancellationToken)
    {
        if (!TryGetActorId(out Guid userId))
            return Unauthorized();

        decimal balance = await db.Balances.AsNoTracking()
            .Where(wallet => wallet.UserId == userId && !wallet.IsDeleted)
            .Select(wallet => (decimal?)wallet.Amount)
            .FirstOrDefaultAsync(cancellationToken) ?? 0m;

        return Ok(new WalletBalanceDto(balance, "GEL"));
    }

    [HttpPost("top-ups")]
    public async Task<ActionResult<WalletTopUpDto>> CreateTopUp(
        CreateWalletTopUpDto dto,
        CancellationToken cancellationToken)
    {
        if (!TryGetActorId(out Guid userId))
            return Unauthorized();
        if (dto.IdempotencyKey == Guid.Empty)
            return BadRequest(new { message = "A non-empty idempotencyKey is required." });
        if (dto.Amount != decimal.Round(dto.Amount, 2))
            return BadRequest(new { message = "Top-up amount must use no more than two decimal places." });
        if (dto.Provider is not (PaymentProvider.TBC or PaymentProvider.BOG or PaymentProvider.Other))
            return BadRequest(new { message = "Choose TBC, BOG, or Other as the top-up provider." });
        if (!await db.Users.AnyAsync(user => user.Id == userId && user.IsActive && !user.IsDeleted,
                cancellationToken))
            return Forbid();

        var existing = await db.WalletTopUps.AsNoTracking()
            .FirstOrDefaultAsync(topUp => topUp.UserId == userId
                && topUp.IdempotencyKey == dto.IdempotencyKey, cancellationToken);
        if (existing != null)
        {
            if (existing.Amount != dto.Amount || existing.Provider != dto.Provider)
                return Conflict(new { message = "The idempotencyKey was already used for a different top-up." });
            return Ok(ToDto(existing));
        }

        var topUp = new WalletTopUp
        {
            UserId = userId,
            Amount = dto.Amount,
            Provider = dto.Provider,
            Status = OrderStatus.Pending,
            IdempotencyKey = dto.IdempotencyKey
        };
        db.WalletTopUps.Add(topUp);
        await db.SaveChangesAsync(cancellationToken);

        return StatusCode(StatusCodes.Status201Created, ToDto(topUp));
    }

    private bool TryGetActorId(out Guid userId) =>
        Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out userId);

    private static WalletTopUpDto ToDto(WalletTopUp topUp) =>
        new(topUp.Id, topUp.Amount, topUp.Currency, topUp.Provider,
            topUp.Status.ToString(), topUp.CreatedAt);
}
