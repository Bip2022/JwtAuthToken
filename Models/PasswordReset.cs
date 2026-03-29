using System.ComponentModel.DataAnnotations;


public class PasswordReset
{


  [Required(ErrorMessage = "Email address is required")]
  [EmailAddress(ErrorMessage = "Invalid email address format")]
  [Display(Name = "Registered Email Address")]
  public string Email { get; set; } = string.Empty;

  [Required]
  [MinLength(8, ErrorMessage = "Password must be at least 8 characters")]
  public string NewPassword { get; set; } = string.Empty;

  [Required]
  [Compare("NewPassword", ErrorMessage = "Passwords do not match")]
  public string? ConfirmPassword { get; set; }

  [Required(ErrorMessage = "Please enter the verification code.")]
  [StringLength(6, MinimumLength = 6, ErrorMessage = "The OTP must be 6 digits.")]
  [RegularExpression(@"^[0-9]*$", ErrorMessage = "OTP must be numeric.")]
  [Display(Name = "Verification Code")]
  public string OtpCode { get; set; } = string.Empty;

  // Useful if you want to allow "Resend OTP" logic
  public bool CanResend { get; set; } = false;
}
