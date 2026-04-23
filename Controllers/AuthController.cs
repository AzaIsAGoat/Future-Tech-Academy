using FutureTech.Models;
using FutureTech.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.Google;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace FutureTech.Controllers
{
        public class AuthController : Controller
        {
            private readonly UserService _userService;

            public AuthController(UserService userService)
            {
                _userService = userService;
            }

            public async Task<IActionResult> Login()
            {
                if (User.Identity.IsAuthenticated)
                    return RedirectToAction("Index", "Student");

                if (!await _userService.AdminExistsAsync())
                    return RedirectToAction("Setup");

                return View(new LoginViewModel());
            }

            [HttpPost]
            [ValidateAntiForgeryToken]
            public async Task<IActionResult> Login(LoginViewModel model)
            {
                if (string.IsNullOrEmpty(model.Email) ||
                    string.IsNullOrEmpty(model.Password))
                {
                    model.Error = "Please enter your email and password.";
                    return View(model);
                }

                var user = await _userService.ValidateLocalLoginAsync(
                    model.Email, model.Password);

                if (user == null)
                {
                    model.Error = "Invalid email or password.";
                    return View(model);
                }

                await SignInUser(user.Email, user.DisplayName, user.Role);
                return RedirectToAction("Index", "Student");
            }

            // First time setup
            public async Task<IActionResult> Setup()
            {
                if (await _userService.AdminExistsAsync())
                    return RedirectToAction("Login");
                return View(new SetupViewModel());
            }

            [HttpPost]
            [ValidateAntiForgeryToken]
            public async Task<IActionResult> Setup(SetupViewModel model)
            {
                if (!ModelState.IsValid) return View(model);

                if (await _userService.AdminExistsAsync())
                    return RedirectToAction("Login");

                var admin = new AppUser
                {
                    Email = model.Email.ToLower(),
                    DisplayName = model.DisplayName,
                    Role = "Admin",
                    IsLocalAccount = true,
                    PasswordHash = PasswordHelper.Hash(model.Password)
                };

                await _userService.AddUserAsync(admin);
                TempData["Success"] = "Admin account created. Please sign in.";
                return RedirectToAction("Login");
            }

            // Google OAuth
            public IActionResult GoogleLogin()
            {
                var properties = new AuthenticationProperties
                {
                    RedirectUri = Url.Action("GoogleResponse", "Auth")
                };
                return Challenge(properties, GoogleDefaults.AuthenticationScheme);
            }

            public async Task<IActionResult> GoogleResponse()
            {
                var result = await HttpContext.AuthenticateAsync(
                    CookieAuthenticationDefaults.AuthenticationScheme);

                if (!result.Succeeded)
                    return RedirectToAction("Login",
                        new { error = "Google authentication failed." });

                var email = result.Principal.FindFirstValue(ClaimTypes.Email);
                var name = result.Principal.FindFirstValue(ClaimTypes.Name);

                // Check if user already exists in DB
                var existingUser = await _userService.GetUserByEmailAsync(email);

                if (existingUser == null)
                {
                    // New Google user — auto create as Viewer
                    var newViewer = new AppUser
                    {
                        Email = email.ToLower(),
                        DisplayName = name,
                        Role = "Viewer",
                        IsLocalAccount = false
                    };
                    await _userService.AddUserAsync(newViewer);
                    await SignInUser(email, name, "Viewer");
                }
                else
                {
                    // Existing user — sign in with their stored role
                    await SignInUser(email, name, existingUser.Role);
                }

                return RedirectToAction("Index", "Student");
            }

            private async Task SignInUser(string email, string name, string role)
            {
                var claims = new List<Claim>
            {
                new Claim(ClaimTypes.Email, email),
                new Claim(ClaimTypes.Name, name ?? email),
                new Claim(ClaimTypes.Role, role)
            };

                var identity = new ClaimsIdentity(claims,
                    CookieAuthenticationDefaults.AuthenticationScheme);

                await HttpContext.SignOutAsync(
                    CookieAuthenticationDefaults.AuthenticationScheme);
                await HttpContext.SignInAsync(
                    CookieAuthenticationDefaults.AuthenticationScheme,
                    new ClaimsPrincipal(identity));
            }

            public async Task<IActionResult> Logout()
            {
                await HttpContext.SignOutAsync(
                    CookieAuthenticationDefaults.AuthenticationScheme);
                return RedirectToAction("Login");
            }

            public IActionResult AccessDenied() => View();
        }
    
}