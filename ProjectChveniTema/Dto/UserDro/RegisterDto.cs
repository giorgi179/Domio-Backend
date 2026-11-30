using System.ComponentModel;
using System.ComponentModel.DataAnnotations;

namespace ProjectChveniTema.Dto.UserDro;


public class RegisterUserDto
{
    [Required(ErrorMessage = "Name is required")]
    [MaxLength(50)]
    public string FirstName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Surname is required")]
    [MaxLength(50)]
    public string LastName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Email is required")]
    [EmailAddress(ErrorMessage = "The email format is incorrect.")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Password is required")]
    [MinLength(8, ErrorMessage = "The password must contain at least 8 characters.")]
    public string Password { get; set; } = string.Empty;
}