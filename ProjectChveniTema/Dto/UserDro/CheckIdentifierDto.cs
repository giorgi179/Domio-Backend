using System.ComponentModel.DataAnnotations;

namespace ProjectChveniTema.Dto.UserDro;

public class CheckIdentifierDto
{
    [Required, MaxLength(256)]
    public string Identifier { get; set; } = string.Empty;
}