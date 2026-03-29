using System.ComponentModel.DataAnnotations;

namespace JwtAuthToken.Models.ViewModels
{
    public class LoginViewModel
    {
        [Required(ErrorMessage = "UsernameOrEmail is required")]
        [StringLength(70, ErrorMessage = "UsernameOrEmail must be under 70 characters")]
        public string UsernameOrEmail { get; set; } = string.Empty;

        [Required(ErrorMessage = "Password is required")]
        [DataType(DataType.Password)]
        [MinLength(6, ErrorMessage = "Password must be at least 6 characters")]
        public string? Password { get; set; }

        [Range(typeof(bool), "false", "true")]
        public bool RememberMe { get; set; }
    }
}