using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace AIRecommendationSystem.Filters
{
    /// <summary>
    /// Global auth filter.
    /// - Public: Home, Auth, Product browsing, Cart Count/DrawerData (read-only)
    /// - Login required: Cart Add/Update/Remove/Checkout, Orders, User Dashboard
    /// - Admin required: Admin controller
    /// </summary>
    public class SessionAuthFilter : IActionFilter
    {
        // Controllers fully open to guests
        private static readonly HashSet<string> PublicControllers = new(StringComparer.OrdinalIgnoreCase)
        {
            "Home", "Auth", "Product"
        };

        // Cart read-only actions allowed without login (just reading session cart)
        private static readonly HashSet<string> CartReadOnlyActions = new(StringComparer.OrdinalIgnoreCase)
        {
            "Count", "DrawerData", "Index"
        };

        public void OnActionExecuting(ActionExecutingContext context)
        {
            var hasPublicAttr = context.ActionDescriptor.EndpointMetadata
                .OfType<PublicAccessAttribute>().Any();
            if (hasPublicAttr) return;

            var controller = context.RouteData.Values["controller"]?.ToString() ?? "";
            var action     = context.RouteData.Values["action"]?.ToString() ?? "";

            // Fully public controllers
            if (PublicControllers.Contains(controller)) return;

            // Cart read-only (view cart, count badge, drawer) — allowed without login
            if (controller.Equals("Cart", StringComparison.OrdinalIgnoreCase)
                && CartReadOnlyActions.Contains(action)) return;

            var userId = context.HttpContext.Session.GetInt32("UserID");

            if (!userId.HasValue)
            {
                // AJAX requests (Add to Cart, Wishlist toggle) — return JSON so JS can handle it
                var isAjax = context.HttpContext.Request.Headers["X-Requested-With"] == "XMLHttpRequest"
                          || context.HttpContext.Request.ContentType?.Contains("application/x-www-form-urlencoded") == true
                             && context.HttpContext.Request.Method == "POST";

                if (isAjax || context.HttpContext.Request.Method == "POST")
                {
                    context.Result = new JsonResult(new
                    {
                        success = false,
                        requireLogin = true,
                        message = "Please login to continue"
                    })
                    { StatusCode = 401 };
                    return;
                }

                var returnUrl = context.HttpContext.Request.Path + context.HttpContext.Request.QueryString;
                context.Result = new RedirectToActionResult("Login", "Auth", new { returnUrl });
                return;
            }

            // Admin-only
            if (controller.Equals("Admin", StringComparison.OrdinalIgnoreCase))
            {
                var role = context.HttpContext.Session.GetString("UserRole");
                if (role != "Admin")
                {
                    context.Result = new RedirectToActionResult("AccessDenied", "Auth", null);
                    return;
                }
            }
        }

        public void OnActionExecuted(ActionExecutedContext context) { }
    }

    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
    public class PublicAccessAttribute : Attribute { }
}
