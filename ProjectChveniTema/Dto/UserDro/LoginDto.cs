using System.ComponentModel.DataAnnotations;

namespace ProjectChveniTema.Dto.UserDro;

public class LoginDto
{
    // Email or phone number
    [Required, StringLength(256, MinimumLength = 3)]
    public string Identifier { get; set; } = string.Empty;

    [Required, StringLength(128, MinimumLength = 8)]
    public string Password { get; set; } = string.Empty;
}