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
        public AuthController(ILogger<BaseController> logger, Session session, KMS_Context context, KmsAltchaService altchaService) 
            : base (logger, session, context) // add the context in this parameter
        {
            _altchaService = altchaService;
        }

        [HttpGet]
        public IActionResult Login()
        {
            var RedirectAction = Check_Session();
            if (RedirectAction != null)
            {
                return RedirectAction;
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
                status = "Active"
            };

    #pragma warning disable CS8604 // Possible null reference argument.
            user.password = new PasswordHasher<User>().HashPassword(user, regModel.Password);
    #pragma warning restore CS8604 // Possible null reference argument.

            await _context.Users.AddAsync(user);
            await _context.SaveChangesAsync();

            return RedirectToAction("Login");
        }

        public IActionResult Logout()
        {
            // Add logout logic here
            _session.Logout();
            return RedirectToAction("Index", "Home");
        }
    }
}
