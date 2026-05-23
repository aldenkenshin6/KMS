using KMS_Project.Controllers;
using KMS_Project.Models;
using KMS_Project.Models.Data_Binding;
using KMS_Project.Services;
using KMS_Project.Services.Sessions;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Diagnostics;
using System.Security.Claims;

namespace KMS_Project.Controllers
{
    public class AuthController : BaseController
    {
        private readonly KmsAltchaService _altchaService;
        private readonly ISmsService _smsService;

        public AuthController(ILogger<BaseController> logger, Session session, KMS_Context context, KmsAltchaService altchaService, ISmsService smsService) 
            : base (logger, session, context) // add the context in this parameter
        {
            _altchaService = altchaService;
            _smsService = smsService;
        }

        [HttpGet]
        public IActionResult Login()
        {
            var RedirectAction = Check_Session();
            if (RedirectAction != null)
            {
                return RedirectAction;
            }

            // Resume lockout countdown on page refresh
            var lockoutEnd = HttpContext.Session.GetString("LockoutEnd");
            if (!string.IsNullOrEmpty(lockoutEnd))
            {
                var lockoutTime = DateTime.Parse(lockoutEnd);
                if (lockoutTime > DateTime.Now)
                {
                    var remainingSeconds = (int)(lockoutTime - DateTime.Now).TotalSeconds;
                    TempData["LoginError"] = $"Too many failed login attempts. Please try again in {remainingSeconds} seconds.";
                    TempData["RemainingSeconds"] = remainingSeconds;
                }
                else
                {
                    // Lockout expired, clear the session
                    HttpContext.Session.Remove("LockoutEnd");
                    HttpContext.Session.Remove("FailedAttempts");
                }
            }

            return View();
        }

        [HttpPost]
        public async Task<IActionResult> Login(LoginViewModel model)
        {
            // Check if user is currently locked out
            var lockoutEnd = HttpContext.Session.GetString("LockoutEnd");
            if (!string.IsNullOrEmpty(lockoutEnd))
            {
                var lockoutTime = DateTime.Parse(lockoutEnd);
                if (lockoutTime > DateTime.Now)
                {
                    var remainingSeconds = (int)(lockoutTime - DateTime.Now).TotalSeconds;
                    TempData["LoginError"] = $"Too many failed login attempts. Please try again in {remainingSeconds} seconds.";
                    TempData["RemainingSeconds"] = remainingSeconds;
                    return RedirectToAction("Login");
                }
                else
                {
                    // Lockout expired, clear the session
                    HttpContext.Session.Remove("LockoutEnd");
                    HttpContext.Session.Remove("FailedAttempts");
                }
            }

            if (!await _altchaService.ValidateAsync(model.AltchaPayLoad))
            {
                TempData["LoginError"] = "Please complete the CAPTCHA verification.";
                return RedirectToAction("Login");
            }

            var user = _context.Users.Include(u => u.Roles)
                .FirstOrDefault(u => u.email == model.Email);

            if (user == null)
            {
                // Increment failed attempts
                IncrementFailedAttempts();
                return RedirectToAction("Login");
            }

            // Check if user account is inactive/archived
            if (user.status != "Active")
            {
                TempData["LoginError"] = "Your account has been deactivated. Please contact the administrator.";
                return RedirectToAction("Login");
            }

            var passwordHasher = new PasswordHasher<User>();
            var result = passwordHasher.VerifyHashedPassword(user, user.password, model.Password);
            

            if (result == PasswordVerificationResult.Failed)
            {
                // Increment failed attempts
                IncrementFailedAttempts();
                return RedirectToAction("Login");
            }

            // Successful login - clear failed attempts
            HttpContext.Session.Remove("FailedAttempts");
            HttpContext.Session.Remove("LockoutEnd");

            // MFA Check - Enforce for any user with a phone number
            if (user != null && !string.IsNullOrEmpty(user.phone_number))
            {
                // Generate 6-digit OTP
                var otp = new Random().Next(100000, 999999).ToString();
                
                // Store in session (expires soon)
                HttpContext.Session.SetString("Pending_MFA_Email", user.email);
                HttpContext.Session.SetString("Pending_MFA_OTP", otp);
                
                // Send SMS via provider
                await _smsService.SendSmsAsync(user.phone_number, $"Your KMS Verification Code is: {otp}");

                return RedirectToAction("VerifyOTP");
            }

            return CompleteLoginSequence(user);
        }

        private IActionResult CompleteLoginSequence(User user)
        {
            // Log successful login
            if (user != null)
            {
                var activityLog = new Activity_Log
                {
                    user_id = user.user_id,
                    action = "User Login",
                    description = "Successfully logged into the system.",
                    log_date = DateTime.Now
                };
                _context.Activity_Logs.Add(activityLog);
                _context.SaveChanges();
            }

            if (user?.Roles?.role_name == "Admin")
            {
                // Session
                _session.Set(user.full_name, user.email, user.user_id, user.Roles?.role_name);
                return RedirectToAction("Index", "Admin");
            }
            else if (user?.Roles?.role_name == "Student")
            {
                // Session
                _session.Set(user.full_name, user.email, user.user_id, user.Roles?.role_name);
                return RedirectToAction("Index", "Student");
            }

            else if (user?.Roles?.role_name == "Content Manager")
            {
                _session.Set(user.full_name, user.email, user.user_id, user.Roles?.role_name);
                return RedirectToAction("Index", "ContentManager");
            }
            else if (user?.Roles?.role_name == "Super Admin")
            {
                _session.Set(user.full_name, user.email, user.user_id, user.Roles?.role_name);
                return RedirectToAction("Index", "SuperAdmin");
            }
            else
            {
                TempData["LoginError"] = "User role is not recognized.";
                return RedirectToAction("Login");
            }
        }

        [HttpGet]
        public IActionResult VerifyOTP()
        {
            var pendingEmail = HttpContext.Session.GetString("Pending_MFA_Email");
            if (string.IsNullOrEmpty(pendingEmail))
            {
                return RedirectToAction("Login");
            }

            return View(new VerifyOTPViewModel { Email = pendingEmail });
        }

        [HttpPost]
        public IActionResult VerifyOTP(VerifyOTPViewModel model)
        {
            var sessionEmail = HttpContext.Session.GetString("Pending_MFA_Email");
            var sessionOtp = HttpContext.Session.GetString("Pending_MFA_OTP");

            if (string.IsNullOrEmpty(sessionEmail) || sessionEmail != model.Email)
            {
                TempData["LoginError"] = "MFA session expired or invalid.";
                return RedirectToAction("Login");
            }

            if (model.OTPCode == sessionOtp)
            {
                // MFA Success! complete the login
                HttpContext.Session.Remove("Pending_MFA_OTP");
                HttpContext.Session.Remove("Pending_MFA_Email");

                var user = _context.Users.Include(u => u.Roles).FirstOrDefault(u => u.email == sessionEmail);
                if (user != null)
                {
                    return CompleteLoginSequence(user);
                }
            }

            TempData["OTPError"] = "Invalid Verification Code. Please try again.";
            return View(model);
        }

        private void IncrementFailedAttempts()
        {
            var failedAttemptsStr = HttpContext.Session.GetString("FailedAttempts");
            int failedAttempts = string.IsNullOrEmpty(failedAttemptsStr) ? 0 : int.Parse(failedAttemptsStr);
            failedAttempts++;

            if (failedAttempts >= 3)
            {
                // Lock out for 60 seconds (1 minute)
                var lockoutEnd = DateTime.Now.AddSeconds(60);
                HttpContext.Session.SetString("LockoutEnd", lockoutEnd.ToString());
                TempData["RemainingSeconds"] = 60;
                TempData["LoginError"] = "Too many failed login attempts. Please try again in 60 seconds.";
            }
            else
            {
                HttpContext.Session.SetString("FailedAttempts", failedAttempts.ToString());
                int remainingAttempts = 3 - failedAttempts;
                TempData["LoginError"] = $"Invalid email or password. {remainingAttempts} attempt(s) remaining.";
            }
        }


        //// Handles route for external authentication
        //[HttpGet]
        //public IActionResult ExternalLogin(string provider)
        //{
        //    var redirectUrl = Url.Action("ExternalLoginCallback", "Auth");
        //    var properties = _signInManager.ConfigureExternalAuthenticationProperties(provider, redirectUrl);

        //    return Challenge(properties, provider);
             
        //}

        //[HttpPost]
        //public async Task<IActionResult> ExternalLoginCallback()
        //{
        //    var info = await _signInManager.GetExternalLoginInfoAsync();
        //    if (info == null)
        //        return RedirectToAction("Login");

        //    var email = info.Principal.FindFirstValue(ClaimTypes.Email);
        //    var provider = info.LoginProvider;
        //    var externalId = info.ProviderKey;

        //    var user = _context.Users
        //        .Include(u => u.Roles)
        //        .FirstOrDefault(u => u.email == email);

        //    if (user == null)
        //    {
        //        user = new User
        //        {
        //            email = email,
        //            full_name = info.Principal.Identity?.Name,
        //            AuthProvider = provider,
        //            ExternalId = externalId,
        //            role_id = 1, // default role
        //            status = "Active",
        //            created_at = DateTime.Now
        //        };

        //        _context.Users.Add(user);
        //        await _context.SaveChangesAsync();
        //    }

        //    // Block local-only accounts from social login
        //    if (user.AuthProvider == "Local")
        //    {
        //        TempData["LoginError"] =
        //            "This account is registered with email/password.";
        //        return RedirectToAction("Login");
        //    }

        //    _session.Set(user.full_name, user.email, user.user_id, user.Roles?.role_name);

        //    return RedirectToAction("Index", user.Roles?.role_name);
        //}

        [HttpGet]
        public IActionResult Register()
        {
            var RedirectAction = Check_Session();
            if (RedirectAction != null)
            {
                return RedirectAction;
            }
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> Register(RegisterViewModel regModel)
        {
            // Validaote Email existence
            if (_context.Users.Any(u => u.email == regModel.Email))
            {
                TempData["RegisterError"] = "Email is already registered";
                return RedirectToAction("Register");
            }

            // Validate passwords match
            if (regModel.Password != regModel.ConfirmPassword)
            {
                TempData["RegisterError"] = "Passwords do not match";
                return RedirectToAction("Register");
            }

            // --- Password Policy Validation ---
            var password = regModel.Password;
            if (string.IsNullOrEmpty(password) || password.Length < 12 ||
                !password.Any(char.IsUpper) ||
                !password.Any(char.IsLower) ||
                !password.Any(char.IsDigit) ||
                !password.Any(ch => !char.IsLetterOrDigit(ch)))
            {
                TempData["RegisterError"] = "Password must be at least 12 characters long and contain at least one uppercase letter, one lowercase letter, one number, and one symbol.";
                return RedirectToAction("Register");
            }

            // Add registration logic here
            // Example: Create user, hash password, save to database

            string middleInitial = string.IsNullOrEmpty(regModel.MiddleInitial) ? "" : regModel.MiddleInitial?.Substring(0, 1) + "."; // to get the intial

            string fullname = $"{regModel.LastName}, {regModel.FirstName} {middleInitial}".Trim();

            var user = new User
            {
                full_name = fullname,
                email = regModel.Email,
                role_id = 1, // Student YEMEN!!
                created_at = DateTime.Now,
                status = "Active",
                phone_number = regModel.PhoneNumber,
                mfa_enabled = regModel.EnableMFA
            };

    #pragma warning disable CS8604 // Possible null reference argument.
            user.password = new PasswordHasher<User>().HashPassword(user, regModel.Password);
    #pragma warning restore CS8604 // Possible null reference argument.

            await _context.Users.AddAsync(user);
            await _context.SaveChangesAsync();

            // Log Registration
            var activityLog = new Activity_Log
            {
                user_id = user.user_id,
                action = "User Registered",
                description = "New student account created.",
                log_date = DateTime.Now
            };
            _context.Activity_Logs.Add(activityLog);
            await _context.SaveChangesAsync();

            return RedirectToAction("Login");
        }

        public IActionResult Logout()
        {
            if (_session.UserId.HasValue)
            {
                var activityLog = new Activity_Log
                {
                    user_id = _session.UserId.Value,
                    action = "User Logout",
                    description = "Successfully logged out of the system.",
                    log_date = DateTime.Now
                };
                _context.Activity_Logs.Add(activityLog);
                _context.SaveChanges();
            }

            // Add logout logic here
            _session.Logout();
            return RedirectToAction("Index", "Home");
        }

        [HttpGet]
        public IActionResult ForgotPassword()
        {
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> ForgotPassword(ForgotPasswordViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var user = await _context.Users.FirstOrDefaultAsync(u => u.email == model.Email);
            if (user == null || user.status != "Active")
            {
                // Don't reveal that the user does not exist or is not confirmed
                TempData["SuccessMessage"] = "If your email matches an active account, a reset link will be sent shortly.";
                return RedirectToAction("ForgotPassword");
            }

            // Generate token and expiration
            var token = Guid.NewGuid().ToString();
            user.ResetToken = token;
            user.ResetTokenExpiration = DateTime.Now.AddHours(1);

            _context.Users.Update(user);
            
            // Log forgot password request
            var activityLog = new Activity_Log
            {
                user_id = user.user_id,
                action = "Password Reset Requested",
                description = "User requested a password reset link.",
                log_date = DateTime.Now
            };
            _context.Activity_Logs.Add(activityLog);
            
            await _context.SaveChangesAsync();

            var resetLink = Url.Action("ResetPassword", "Auth", new { email = model.Email, token = token }, Request.Scheme);

            // TODO: In a real app, send the link via email.
            // For now, we will log it to the console.
            Console.WriteLine($"Reset Link: {resetLink}");
            
            // To facilitate testing right now:
            TempData["SuccessMessage"] = $"If your email matches an active account, a reset link will be sent shortly. (Demo Link: {resetLink})";

            return RedirectToAction("ForgotPassword");
        }

        [HttpGet]
        public IActionResult ResetPassword(string email, string token)
        {
            if (string.IsNullOrEmpty(email) || string.IsNullOrEmpty(token))
            {
                TempData["LoginError"] = "Invalid password reset token.";
                return RedirectToAction("Login");
            }

            var model = new ResetPasswordViewModel { Email = email, Token = token };
            return View(model);
        }

        [HttpPost]
        public async Task<IActionResult> ResetPassword(ResetPasswordViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var user = await _context.Users.FirstOrDefaultAsync(u => u.email == model.Email);
            if (user == null)
            {
                TempData["LoginError"] = "Invalid password reset request.";
                return RedirectToAction("Login");
            }

            // Verify token
            if (user.ResetToken != model.Token || user.ResetTokenExpiration < DateTime.Now)
            {
                TempData["LoginError"] = "Your password reset token is invalid or has expired.";
                return RedirectToAction("Login");
            }

            // Reset password
            var passwordHasher = new PasswordHasher<User>();
            user.password = passwordHasher.HashPassword(user, model.NewPassword);
            user.ResetToken = null;
            user.ResetTokenExpiration = null;

            _context.Users.Update(user);

            // Log password reset completion
            var activityLog = new Activity_Log
            {
                user_id = user.user_id,
                action = "Password Reset Completed",
                description = "User successfully reset their password via token.",
                log_date = DateTime.Now
            };
            _context.Activity_Logs.Add(activityLog);

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Your password has been reset successfully. Please log in.";
            return RedirectToAction("Login");
        }
    }
}
