using AIRecommendationSystem.Data;
using AIRecommendationSystem.Filters;
using AIRecommendationSystem.Models;
using Microsoft.AspNetCore.Mvc;

namespace AIRecommendationSystem.Controllers
{
    public class AuthController : Controller
    {
        private readonly UserRepository _users;

        public AuthController(UserRepository users) => _users = users;

        // GET: /Auth/Login
        public IActionResult Login(string? returnUrl = null)
        {
            if (HttpContext.Session.GetInt32("UserID").HasValue)
                return RedirectToAction("Index", "Home");

            ViewBag.ReturnUrl = returnUrl;
            return View();
        }

        // POST: /Auth/Login
        [HttpPost, ValidateAntiForgeryToken]
        public IActionResult Login(LoginViewModel model, string? returnUrl = null)
        {
            if (!ModelState.IsValid) return View(model);

            var user = _users.Login(model.Email, model.Password);
            if (user == null)
            {
                ModelState.AddModelError("", "Invalid email or password.");
                return View(model);
            }

            HttpContext.Session.SetInt32("UserID", user.UserID);
            HttpContext.Session.SetString("UserName", user.Name);
            HttpContext.Session.SetString("UserRole", user.Role);

            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
                return Redirect(returnUrl);

            return user.Role == "Admin"
                ? RedirectToAction("Dashboard", "Admin")
                : RedirectToAction("Index", "Home");
        }

        // GET: /Auth/Register
        public IActionResult Register()
        {
            if (HttpContext.Session.GetInt32("UserID").HasValue)
                return RedirectToAction("Index", "Home");
            return View();
        }

        // POST: /Auth/Register
        [HttpPost, ValidateAntiForgeryToken]
        public IActionResult Register(RegisterViewModel model)
        {
            if (!ModelState.IsValid) return View(model);

            if (_users.EmailExists(model.Email))
            {
                ModelState.AddModelError("Email", "This email is already registered.");
                return View(model);
            }

            var userId = _users.Register(model.Name, model.Email, model.Password);
            HttpContext.Session.SetInt32("UserID", userId);
            HttpContext.Session.SetString("UserName", model.Name);
            HttpContext.Session.SetString("UserRole", "User");

            TempData["Toast"] = "Welcome to NeoShop AI! 🎉";
            return RedirectToAction("Index", "Home");
        }

        // POST: /Auth/Logout
        [HttpPost, ValidateAntiForgeryToken]
        public IActionResult Logout()
        {
            HttpContext.Session.Clear();
            return RedirectToAction("Index", "Home");
        }

        // GET: /Auth/AccessDenied
        public IActionResult AccessDenied()
        {
            return View();
        }
    }
}
