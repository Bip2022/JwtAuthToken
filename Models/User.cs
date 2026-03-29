using System.ComponentModel.DataAnnotations;
using JwtAuthToken.Models;
public class User
{
  public int Id { get; set; }
  [Required(ErrorMessage = "Username is required")]
  public string Username { get; set; } = string.Empty;

  [Required(ErrorMessage = "Email is required")]
  [EmailAddress(ErrorMessage = "Invalid Email Address")]
  public string Email { get; set; } = string.Empty;

  [Required(ErrorMessage = "Password is required")]
  [DataType(DataType.Password)]
  public string? Password { get; set; }

  [Required(ErrorMessage = "Role is required")]
  public UserRole Role { get; set; }

  public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

  // 🔥 add this
  public DateTime CanResendAt { get; set; } =DateTime.UtcNow;

  public bool IsEmailConfirmed { get; set; } = false;
  public string? EmailToken { get; set; }

  

}
