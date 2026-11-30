using System.ComponentModel.DataAnnotations;

namespace ProjectChveniTema.Dto.Support;

public sealed class CreateSupportConversationDto : IValidatableObject
{
    [Required, StringLength(120)]
    public string Subject { get; set; } = string.Empty;

    [Required, StringLength(5000)]
    public string Message { get; set; } = string.Empty;

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (string.IsNullOrWhiteSpace(Subject))
            yield return new ValidationResult("Subject cannot be blank.", [nameof(Subject)]);
        if (Subject.Contains('\r') || Subject.Contains('\n'))
            yield return new ValidationResult("Subject cannot contain line breaks.", [nameof(Subject)]);
        if (string.IsNullOrWhiteSpace(Message))
            yield return new ValidationResult("Message cannot be blank.", [nameof(Message)]);
    }
}

public sealed class CreateSupportMessageDto : IValidatableObject
{
    [Required, StringLength(5000)]
    public string Message { get; set; } = string.Empty;

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (string.IsNullOrWhiteSpace(Message))
            yield return new ValidationResult("Message cannot be blank.", [nameof(Message)]);
    }
}

public sealed record SupportMessageDto(
    Guid Id,
    Guid ConversationId,
    Guid SenderUserId,
    string SenderFirstName,
    string SenderLastName,
    string SenderEmail,
    string SenderRole,
    string Message,
    DateTime CreatedAt);

public sealed record SupportConversationListItemDto(
    Guid Id,
    string Subject,
    string Status,
    Guid OwnerUserId,
    string OwnerFirstName,
    string OwnerLastName,
    string OwnerEmail,
    DateTime CreatedAt,
    DateTime UpdatedAt,
    DateTime LastMessageAt,
    string? LastMessagePreview);

public sealed record SupportConversationDetailsDto(
    Guid Id,
    string Subject,
    string Status,
    Guid OwnerUserId,
    string OwnerFirstName,
    string OwnerLastName,
    string OwnerEmail,
    DateTime CreatedAt,
    DateTime UpdatedAt,
    DateTime LastMessageAt,
    IReadOnlyList<SupportMessageDto> Messages);

public sealed record SupportConversationPageDto(
    IReadOnlyList<SupportConversationListItemDto> Items,
    int Page,
    int PageSize,
    int TotalCount);

public sealed record SupportMessageCreateResultDto(
    SupportConversationDetailsDto Conversation,
    SupportMessageDto SentMessage,
    bool NotificationSent,
    string? NotificationError);
