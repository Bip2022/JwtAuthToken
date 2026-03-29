using System.ComponentModel.DataAnnotations;

namespace JwtAuthToken.Models.ViewModels
{
  public class RegisterViewModel
  {
    [Required(ErrorMessage = "Username is required")]
    [StringLength(50, ErrorMessage = "Username must be under 50 characters")]
    public string Username { get; set; } = string.Empty;

    [Required(ErrorMessage = "Email is required")]
    [EmailAddress(ErrorMessage = "Invalid email format")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Password is required")]
    [DataType(DataType.Password)]
    [MinLength(6, ErrorMessage = "Password must be at least 6 characters")]
    public string? Password { get; set; }

    [Required(ErrorMessage = "Confirm Password is required")]
    [DataType(DataType.Password)]
    [Compare("Password", ErrorMessage = "Passwords do not match")]
    public string? ConfirmPassword { get; set; }

    [Required(ErrorMessage = "Role is required")]


    public UserRole Role { get; set; }
  }
}