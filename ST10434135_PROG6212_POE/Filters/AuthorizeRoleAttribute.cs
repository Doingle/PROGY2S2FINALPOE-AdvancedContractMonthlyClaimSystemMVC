using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using ST10434135_PROG6212_POE.Models;

namespace ST10434135_PROG6212_POE.Filters
{
    //-------------------------------------------------------------------------------------------------------
    //authorization filter attribute for role-based access control to controllers and actions
    public class AuthorizeRoleAttribute : Attribute, IAuthorizationFilter
    {
        private readonly UserRole[] _allowedRoles;

        //-------------------------------------------------------------------------------------------------------
        //constructor initializes filter with allowed user roles for access control
        public AuthorizeRoleAttribute(params UserRole[] allowedRoles)
        {
            _allowedRoles = allowedRoles;
        }

        //-------------------------------------------------------------------------------------------------------
        //this method validates user session and role permissions before allowing access
        public void OnAuthorization(AuthorizationFilterContext context)
        {
            var userId = context.HttpContext.Session.GetInt32("UserId");
            var userRole = context.HttpContext.Session.GetString("UserRole");

            if (userId == null || userRole == null)
            {
                context.Result = new RedirectToActionResult("Login", "UserAccount", null);
                return;
            }

            if (Enum.TryParse<UserRole>(userRole, out var role) && _allowedRoles.Contains(role))
            {
                return;
            }

            context.Result = new ForbidResult();
        }
    }
}

//----------------------------------------------------------------------EOF----------------------------------------------------------------------