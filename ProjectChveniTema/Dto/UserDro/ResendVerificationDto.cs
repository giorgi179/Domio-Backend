using System.ComponentModel.DataAnnotations;

namespace ProjectChveniTema.Dto.UserDro;

public class ResendVerificationDto
{
    [Required]
    [EmailAddress]
    public string Email { get; set; } = string.Empty;
}
