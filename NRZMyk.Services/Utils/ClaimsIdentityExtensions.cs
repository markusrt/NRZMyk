using System.Security.Claims;
using NRZMyk.Services.Models;
using ClaimTypes = System.Security.Claims.ClaimTypes;

namespace NRZMyk.Services.Utils
{
    public static class ClaimsIdentityExtensions
    {
        private static readonly Role[] SingleRoles = { Role.Guest, Role.User, Role.SuperUser, Role.Admin };

        /// <summary>Adds one role claim per role contained in the given flags.</summary>
        public static void AddRoleClaims(this ClaimsIdentity identity, Role role)
        {
            foreach (var singleRole in SingleRoles)
            {
                if (role.HasFlag(singleRole))
                {
                    identity.AddClaim(new Claim(ClaimTypes.Role, singleRole.ToString()));
                }
            }
        }
    }
}
