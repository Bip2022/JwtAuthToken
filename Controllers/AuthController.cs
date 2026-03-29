using System.Security.Claims;
using JwtAuthToken.Data;
using JwtAuthToken.Migrations;
using JwtAuthToken.Models.ViewModels;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace JwtAuthToken.Controllers
{
  public class AuthController : Controller
  {
    private readonly AppDbContext _context;
    private readonly ILogger<AuthController> _logger;
    private readonly JwtTokenGenerator _jwtService;
    private readonly IConfiguration _config;
    private readonly EmailService _email;

    public AuthController(AppDbContext context, ILogger<AuthController> logger, JwtTokenGenerator jwtService, IConfiguration config, EmailService email)
    {
      _context = context;
      _logger = logger;
      _config = config;
      _email = email;
      _jwtService = jwtService;
    }

    //Register
    [HttpGet]
    [AllowAnonymous]
    public IActionResult Register()
    {
      _logger.LogInformation("Register Page is Requested");

      return View();
    }

    [HttpPost]
    [AllowAnonymous]
    public async Task<IActionResult> Register(RegisterViewModel model)
    {

      if (!ModelState.IsValid)
      {
        TempData["ErrorMessage"] = "Invalid input data. Please check your form.";
        return View(model);
      }
      var existingUser = _context.Users.FirstOrDefault(x => x.Email == model.Email);
      if (existingUser != null)
      {
        TempData["ErrorMessage"] = "Email already exists.";
        return View(model);
      }
      // 🔥 Token generate
      var token = Guid.NewGuid().ToString();

      // ViewModel → User mapping
      var user = new User
      {
        Username = model.Username,
        Email = model.Email,
        Password = BCrypt.Net.BCrypt.HashPassword(model.Password),
        EmailToken = token,
        IsEmailConfirmed = false
      };

      _context.Users.Add(user);
      await _context.SaveChangesAsync();

      _logger.LogInformation("New User Registered: {Username}", user.Username);

      var confirmationLink = Url.Action("ConfirmEmail", "Auth", new { token = token }, Request.Scheme);

      await _email.SendEmailAsync(user.Email, "Email Confirmation", $"Click to confirm: {confirmationLink}");
      TempData["SuccessMessage"] = "Registration successful! Please check your email to confirm your account.";

      _logger.LogInformation("Email Confirmation Sent to {Email}", user.Email);

      return RedirectToAction("Login");
    }
    [HttpGet]
    [AllowAnonymous]
    public async Task<IActionResult> ConfirmEmail(string token)
    {
      if (string.IsNullOrEmpty(token))
        return BadRequest("Invalid token");

      var user = await _context.Users
          .FirstOrDefaultAsync(x => x.EmailToken == token);

      if (user == null)
        return NotFound("Invalid or expired token");

      if (user.IsEmailConfirmed)
        return BadRequest("Already confirmed");

      user.IsEmailConfirmed = true;
      user.EmailToken = null;

      await _context.SaveChangesAsync();

      return Ok("Email confirmed successfully");
    }

    //Login
    [HttpGet]
    [AllowAnonymous]
    public IActionResult Login()
    {
      _logger.LogInformation("Login Page is Requested");

      return View();
    }

    [HttpPost]
    [AllowAnonymous]
    public async Task<IActionResult> Login(LoginViewModel model)
    {
      if (!ModelState.IsValid)
      {
        TempData["ErrorMessage"] = "Invalid input data. Please check your form.";
        return View(model);
      }


      var user = await _context.Users.FirstOrDefaultAsync(x =>
          x.Email == model.UsernameOrEmail ||
          x.Username == model.UsernameOrEmail);
      if (user == null || !BCrypt.Net.BCrypt.Verify(model.Password, user.Password))
      {
        _logger.LogWarning("Failed Login Attempt for {UsernameOrEmail}", model.UsernameOrEmail);
        TempData["ErrorMessage"] = "Invalid username/email or password.";
        return View(model);
      }

      if (!user.IsEmailConfirmed)
      {
        _logger.LogWarning("Login Attempt with Unconfirmed Email: {Email}", user.Email);
        TempData["ErrorMessage"] = "Please confirm your email before logging in.";
        return View(model);
      }

      var claims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
                new Claim(ClaimTypes.Name, user.Username),
                new Claim(ClaimTypes.Email, user.Email)
            };

      var claimsIdentity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
      var authProperties = new AuthenticationProperties
      {
        IsPersistent = model.RememberMe
      };

      await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, new ClaimsPrincipal(claimsIdentity), authProperties);

      _logger.LogInformation("User Logged In: {Username}", user.Username);

      return RedirectToAction("Dashboard", "Home");
    }


    //Logout
    [HttpGet]
    [Authorize]
    public async Task<IActionResult> Logout()
    {
      var username = User.Identity?.Name ?? "Unknown User";

      await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);

      _logger.LogInformation("User {Username} Logged Out", username);

      TempData["SuccessMessage"] = "You have been logged out successfully.";

      return RedirectToAction("Index", "Home");
    }

    //Forgot Password
    [HttpGet]
    [AllowAnonymous]
    public IActionResult ForgotPassword()
    {
      _logger.LogInformation("Forgot Password Page is Requested");

      return View();
    }

    [HttpPost]
    [AllowAnonymous]
    public async Task<IActionResult> ForgotPassword(ForgotPasswordViewModel model)
    {
      if (!ModelState.IsValid)
      {
        TempData["ErrorMessage"] = "Invalid input data. Please check your form.";
        return View(model);
      }

      var user = await _context.Users.FirstOrDefaultAsync(x => x.Email == model.Email);
      if (user == null)
      {
        _logger.LogWarning("Password Reset Attempt for Non-Existent Email: {Email}", model.Email);
        TempData["ErrorMessage"] = "Email not found.";
        return View(model);
      }

      // Delete old OTPs for this email
      var oldOtps = _context.OtpVerifications.Where(x => x.Email == model.Email);
      _context.OtpVerifications.RemoveRange(oldOtps);
      await _context.SaveChangesAsync();

      //6-digit OTP generate
      var otp = new Random().Next(100000, 999999).ToString();

      //save OTP in seperate table
      var otpRecord = new OtpVerification
      {
        Email = user.Email,
        OtpCode = otp,
        ExpiryTime = DateTime.UtcNow.AddMinutes(5),
        IsUsed = false
      };
      _context.OtpVerifications.Add(otpRecord);
      _logger.LogInformation("OTP Generated for Email: {Email}", user.Email);

      await _context.SaveChangesAsync();
      //send OTP to email
      await _email.SendEmailAsync(
       model.Email,
       "Password Reset OTP",
       $"Your OTP code is: {otp}"
   );

      _logger.LogInformation("Password Reset OTP Sent to Email: {Email}", user.Email);
      TempData["SuccessMessage"] = "Password reset link has been sent to your email.";

      // redirect to OTP verify page
      return RedirectToAction("VerifyOtp", new { email = model.Email });
    }

    [HttpGet]
    [AllowAnonymous]
    public IActionResult VerifyOtp(string email)
    {
      if (string.IsNullOrEmpty(email))
      {
        _logger.LogWarning("OTP Verification Attempt without Email");
        TempData["ErrorMessage"] = "Email is required for OTP verification.";
      }

      var model = new OtpVerification
      {
        Email = email
      };

      return View(model);
    }


    [HttpPost]
    [AllowAnonymous]
    public async Task<IActionResult> VerifyOtp(OtpVerification model)
    {
      if (string.IsNullOrEmpty(model.Email) || string.IsNullOrEmpty(model.OtpCode))
      {
        TempData["ErrorMessage"] = "Email and OTP are required";
        return View(model);
      }

      var otpRecord = await _context.OtpVerifications.FirstOrDefaultAsync(x =>
          x.Email == model.Email &&
          x.OtpCode == model.OtpCode
      );

      if (otpRecord == null)
      {
        _logger.LogWarning("Invalid OTP Attempt for Email: {Email}", model.Email);
        TempData["ErrorMessage"] = "Invalid OTP";
        return View(model);
      }

      // Check if OTP is already used
      if (otpRecord.IsUsed)
      {
        _logger.LogWarning("Already used OTP Attempt for Email: {Email}", model.Email);
        TempData["ErrorMessage"] = "OTP has already been used";
        return View(model);
      }

      // Check if OTP is expired
      if (otpRecord.ExpiryTime < DateTime.UtcNow)
      {
        _logger.LogWarning("Expired OTP Attempt for Email: {Email}", model.Email);
        TempData["ErrorMessage"] = "OTP has expired. Please request a new one.";
        return View(model);
      }

      // Mark OTP as used
      otpRecord.IsUsed = true;
      await _context.SaveChangesAsync();
      _logger.LogInformation("OTP Verified Successfully for Email: {Email}", model.Email);
      TempData["SuccessMessage"] = "OTP verified successfully";

      return RedirectToAction("ResetPassword", new { email = model.Email });
    }



    [HttpGet]
    [AllowAnonymous]
    public IActionResult ResetPassword(string email)
    {
      if (string.IsNullOrEmpty(email))
        return BadRequest("Email is required");

      var model = new ResetPasswordViewModel { Email = email };
      return View(model);
    }

    [HttpPost]
    [AllowAnonymous]
    public async Task<IActionResult> ResetPassword(ResetPasswordViewModel model)
    {
      if (!ModelState.IsValid)
      {
        TempData["ErrorMessage"] = "Invalid input data. Please check your form.";
        return View(model);
      }

      var user = await _context.Users.FirstOrDefaultAsync(x => x.Email == model.Email);
      if (user == null)
      {
        TempData["ErrorMessage"] = "User not found.";
        return View(model);
      }

      // Update password
      user.Password = BCrypt.Net.BCrypt.HashPassword(model.NewPassword);
      await _context.SaveChangesAsync();

      _logger.LogInformation("Password Reset Successfully for User: {Email}", user.Email);

      TempData["SuccessMessage"] = "Password has been reset successfully. Please login with your new password.";
      return RedirectToAction("Dashboard", "Home");
    }

  }

}