using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ProjectChveniTema.Data;
using ProjectChveniTema.Dto.Support;
using ProjectChveniTema.Enums.UserEnums;
using ProjectChveniTema.Interfaces;
using ProjectChveniTema.Models;

namespace ProjectChveniTema.Controllers;

[ApiController]
[Route("api/support/conversations")]
[Authorize]
public sealed class SupportController(
    DataBase db,
    IEmailSender emailSender,
    ILogger<SupportController> logger) : ControllerBase
{
    private const int DefaultPageSize = 20;
    private const int MaximumPageSize = 100;
    private const int MaximumPageNumber = 1_000_000;

    [HttpGet]
    public async Task<ActionResult<SupportConversationPageDto>> GetConversations(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = DefaultPageSize,
        CancellationToken cancellationToken = default)
    {
        var sender = await GetCurrentUserAsync(cancellationToken);
        if (sender == null) return Unauthorized();

        page = Math.Clamp(page, 1, MaximumPageNumber);
        pageSize = Math.Clamp(pageSize, 1, MaximumPageSize);

        var query = db.Set<SupportConversation>().AsNoTracking()
            .Where(conversation => !conversation.IsDeleted);
        if (!IsSupportStaff(sender.Role))
            query = query.Where(conversation => conversation.UserId == sender.Id);

        int total = await query.CountAsync(cancellationToken);
        var rows = await query
            .OrderByDescending(conversation => conversation.LastMessageAt)
            .ThenByDescending(conversation => conversation.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(conversation => new
            {
                conversation.Id,
                conversation.Subject,
                Status = conversation.Status.ToString(),
                OwnerUserId = conversation.UserId,
                OwnerFirstName = conversation.User.FirstName,
                OwnerLastName = conversation.User.LastName,
                OwnerEmail = conversation.User.Email,
                conversation.CreatedAt,
                conversation.UpdatedAt,
                conversation.LastMessageAt,
                LastMessagePreview = conversation.Messages
                    .Where(message => !message.IsDeleted)
                    .OrderByDescending(message => message.CreatedAt)
                    .Select(message => message.Message)
                    .FirstOrDefault()
            })
            .ToListAsync(cancellationToken);

        var items = rows.Select(row => new SupportConversationListItemDto(
            row.Id,
            row.Subject,
            row.Status,
            row.OwnerUserId,
            row.OwnerFirstName,
            row.OwnerLastName,
            row.OwnerEmail,
            row.CreatedAt,
            row.UpdatedAt,
            row.LastMessageAt,
            row.LastMessagePreview is { Length: > 200 } preview
                ? preview[..200]
                : row.LastMessagePreview))
            .ToList();

        return Ok(new SupportConversationPageDto(items, page, pageSize, total));
    }

    [HttpPost]
    public async Task<ActionResult<SupportMessageCreateResultDto>> CreateConversation(
        CreateSupportConversationDto dto,
        CancellationToken cancellationToken)
    {
        var sender = await GetCurrentUserAsync(cancellationToken);
        if (sender == null) return Unauthorized();

        DateTime now = DateTime.UtcNow;
        var conversation = new SupportConversation
        {
            UserId = sender.Id,
            Subject = dto.Subject.Trim(),
            Status = SupportConversationStatus.Open,
            CreatedAt = now,
            UpdatedAt = now,
            LastMessageAt = now
        };
        var message = CreateMessage(conversation, sender, dto.Message, now);
        conversation.Messages.Add(message);
        db.Add(conversation);
        await db.SaveChangesAsync(cancellationToken);

        var (notificationSent, notificationError) = await NotifySupportAsync(
            conversation, message, cancellationToken);
        var messageDto = ToDto(message);
        var details = new SupportConversationDetailsDto(
            conversation.Id,
            conversation.Subject,
            conversation.Status.ToString(),
            sender.Id,
            sender.FirstName,
            sender.LastName,
            sender.Email,
            conversation.CreatedAt,
            conversation.UpdatedAt,
            conversation.LastMessageAt,
            [messageDto]);
        var result = new SupportMessageCreateResultDto(
            details, messageDto, notificationSent, notificationError);

        return CreatedAtAction(nameof(GetConversation), new { id = conversation.Id }, result);
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<SupportConversationDetailsDto>> GetConversation(
        Guid id,
        CancellationToken cancellationToken)
    {
        var sender = await GetCurrentUserAsync(cancellationToken);
        if (sender == null) return Unauthorized();

        var conversation = await db.Set<SupportConversation>().AsNoTracking()
            .Where(item => item.Id == id && !item.IsDeleted
                && (IsSupportStaff(sender.Role) || item.UserId == sender.Id))
            .Select(item => new
            {
                item.Id,
                item.Subject,
                Status = item.Status.ToString(),
                OwnerUserId = item.UserId,
                OwnerFirstName = item.User.FirstName,
                OwnerLastName = item.User.LastName,
                OwnerEmail = item.User.Email,
                item.CreatedAt,
                item.UpdatedAt,
                item.LastMessageAt,
                Messages = item.Messages
                    .Where(message => !message.IsDeleted)
                    .OrderBy(message => message.CreatedAt)
                    .Select(message => new SupportMessageDto(
                        message.Id,
                        message.ConversationId,
                        message.SenderUserId,
                        message.SenderFirstName,
                        message.SenderLastName,
                        message.SenderEmail,
                        message.SenderRole,
                        message.Message,
                        message.CreatedAt))
                    .ToList()
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (conversation == null)
            return NotFound(new { message = "Support conversation not found." });

        return Ok(new SupportConversationDetailsDto(
            conversation.Id,
            conversation.Subject,
            conversation.Status,
            conversation.OwnerUserId,
            conversation.OwnerFirstName,
            conversation.OwnerLastName,
            conversation.OwnerEmail,
            conversation.CreatedAt,
            conversation.UpdatedAt,
            conversation.LastMessageAt,
            conversation.Messages));
    }

    [HttpPost("{id:guid}/messages")]
    public async Task<ActionResult<SupportMessageCreateResultDto>> AddMessage(
        Guid id,
        CreateSupportMessageDto dto,
        CancellationToken cancellationToken)
    {
        var sender = await GetCurrentUserAsync(cancellationToken);
        if (sender == null) return Unauthorized();

        var conversation = await db.Set<SupportConversation>()
            .Include(item => item.User)
            .FirstOrDefaultAsync(item => item.Id == id && !item.IsDeleted
                && (IsSupportStaff(sender.Role) || item.UserId == sender.Id), cancellationToken);
        if (conversation == null)
            return NotFound(new { message = "Support conversation not found." });

        DateTime now = DateTime.UtcNow;
        var message = CreateMessage(conversation, sender, dto.Message, now);
        conversation.Status = IsSupportStaff(sender.Role)
            ? SupportConversationStatus.Answered
            : SupportConversationStatus.Open;
        conversation.LastMessageAt = now;
        conversation.UpdatedAt = now;
        db.Add(message);
        await db.SaveChangesAsync(cancellationToken);

        var (notificationSent, notificationError) = IsSupportStaff(sender.Role)
            ? await NotifyConversationOwnerAsync(conversation, message, cancellationToken)
            : await NotifySupportAsync(conversation, message, cancellationToken);

        var messageDto = ToDto(message);
        var details = await GetConversationDetailsAsync(conversation.Id, cancellationToken);
        var result = new SupportMessageCreateResultDto(
            details!, messageDto, notificationSent, notificationError);
        return CreatedAtAction(nameof(GetConversation), new { id }, result);
    }

    private async Task<User?> GetCurrentUserAsync(CancellationToken cancellationToken)
    {
        string? value = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!Guid.TryParse(value, out Guid userId)) return null;

        return await db.Users.FirstOrDefaultAsync(user =>
            user.Id == userId && user.IsActive && !user.IsDeleted, cancellationToken);
    }

    private static bool IsSupportStaff(UserEnum role) =>
        role is UserEnum.Admin or UserEnum.Support;

    private static SupportMessage CreateMessage(
        SupportConversation conversation,
        User sender,
        string body,
        DateTime now) =>
        new()
        {
            Conversation = conversation,
            ConversationId = conversation.Id,
            SenderUserId = sender.Id,
            SenderUser = sender,
            SenderFirstName = sender.FirstName,
            SenderLastName = sender.LastName,
            SenderEmail = sender.Email,
            SenderRole = sender.Role.ToString(),
            Message = body.Trim(),
            CreatedAt = now,
            UpdatedAt = now
        };

    private static SupportMessageDto ToDto(SupportMessage message) =>
        new(
            message.Id,
            message.ConversationId,
            message.SenderUserId,
            message.SenderFirstName,
            message.SenderLastName,
            message.SenderEmail,
            message.SenderRole,
            message.Message,
            message.CreatedAt);

    private async Task<SupportConversationDetailsDto?> GetConversationDetailsAsync(
        Guid id,
        CancellationToken cancellationToken) =>
        await db.Set<SupportConversation>().AsNoTracking()
            .Where(item => item.Id == id && !item.IsDeleted)
            .Select(item => new SupportConversationDetailsDto(
                item.Id,
                item.Subject,
                item.Status.ToString(),
                item.UserId,
                item.User.FirstName,
                item.User.LastName,
                item.User.Email,
                item.CreatedAt,
                item.UpdatedAt,
                item.LastMessageAt,
                item.Messages.Where(message => !message.IsDeleted)
                    .OrderBy(message => message.CreatedAt)
                    .Select(message => new SupportMessageDto(
                        message.Id,
                        message.ConversationId,
                        message.SenderUserId,
                        message.SenderFirstName,
                        message.SenderLastName,
                        message.SenderEmail,
                        message.SenderRole,
                        message.Message,
                        message.CreatedAt))
                    .ToList()))
            .FirstOrDefaultAsync(cancellationToken);

    private async Task<(bool Sent, string? Error)> NotifySupportAsync(
        SupportConversation conversation,
        SupportMessage message,
        CancellationToken cancellationToken)
    {
        var supportEmails = await db.Users.AsNoTracking()
            .Where(user => user.Role == UserEnum.Support && user.IsActive && !user.IsDeleted)
            .Select(user => user.Email)
            .Distinct()
            .ToListAsync(cancellationToken);
        if (supportEmails.Count == 0)
        {
            const string error = "The message was saved, but no active Support users are registered to notify.";
            logger.LogWarning("Support message {MessageId} was saved, but there are no active Support recipients.",
                message.Id);
            return (false, error);
        }

        string htmlBody = $"""
            <p>A new support message was sent.</p>
            <p><strong>From:</strong> {HtmlEncoder.Default.Encode(message.SenderFirstName)} {HtmlEncoder.Default.Encode(message.SenderLastName)}
            ({HtmlEncoder.Default.Encode(message.SenderEmail)})</p>
            <p><strong>Subject:</strong> {HtmlEncoder.Default.Encode(conversation.Subject)}</p>
            <p>{HtmlEncoder.Default.Encode(message.Message).Replace("\n", "<br />")}</p>
            """;

        int sentCount = 0;
        foreach (string supportEmail in supportEmails)
        {
            if (await emailSender.SendEmailAsync(
                    supportEmail,
                    $"Support message: {conversation.Subject}",
                    htmlBody,
                    cancellationToken))
                sentCount++;
        }

        if (sentCount == supportEmails.Count) return (true, null);

        string failure = sentCount == 0
            ? "The message was saved, but notification email delivery failed for all Support recipients."
            : $"The message was saved and sent to {sentCount} of {supportEmails.Count} Support recipients; other notifications failed.";
        logger.LogError("Support message {MessageId} notification delivery succeeded for {SentCount} of {RecipientCount} recipients.",
            message.Id, sentCount, supportEmails.Count);
        return (false, failure);
    }

    private async Task<(bool Sent, string? Error)> NotifyConversationOwnerAsync(
        SupportConversation conversation,
        SupportMessage message,
        CancellationToken cancellationToken)
    {
        string htmlBody = $"""
            <p>Support replied to your conversation.</p>
            <p><strong>Subject:</strong> {HtmlEncoder.Default.Encode(conversation.Subject)}</p>
            <p>{HtmlEncoder.Default.Encode(message.Message).Replace("\n", "<br />")}</p>
            """;

        bool sent = await emailSender.SendEmailAsync(
            conversation.User.Email,
            $"Support reply: {conversation.Subject}",
            htmlBody,
            cancellationToken);
        if (!sent)
        {
            const string error = "The reply was saved, but the email notification could not be delivered.";
            logger.LogError("Support reply {MessageId} was saved, but notification delivery failed.", message.Id);
            return (false, error);
        }

        return (true, null);
    }
}
