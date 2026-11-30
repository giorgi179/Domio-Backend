using System.ComponentModel.DataAnnotations;

namespace ProjectChveniTema.Dto.UserDro;

public class RefreshTokenDto
{
    [Required] public string RefreshToken { get; set; } = string.Empty;
}
