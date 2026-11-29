using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Text.Json;
using NRZMyk.Services.Models;
using ClaimTypes = NRZMyk.Services.Models.ClaimTypes;

namespace NRZMyk.Services.Utils
{
    public static class ClaimsExtensions
    {
        public static string Name(this IEnumerable<Claim> claims)
        {
            return claims.FirstOrDefault(c => c.Type == "name")?.Value;
        }

        public static string Address(this IEnumerable<Claim> claims)
        {
            return claims.FirstOrDefault(c => c.Type == "streetAddress")?.Value;
        }

        public static string Postalcode(this IEnumerable<Claim> claims)
        {
            return claims.FirstOrDefault(c => c.Type == "postalCode")?.Value;
        }

        public static string City(this IEnumerable<Claim> claims)
        {
            return claims.FirstOrDefault(c => c.Type == "city")?.Value;
        }

        public static string OrganizationId(this IEnumerable<Claim> claims)
        {
            return claims.FirstOrDefault(c => c.Type == ClaimTypes.Organization)?.Value;
        }

        public static string Country(this IEnumerable<Claim> claims)
        {
            return claims.FirstOrDefault(c => c.Type == "country")?.Value;
        }

        public static Guid ObjectId(this IEnumerable<Claim> claims)
        {
            var objectId = claims.FirstOrDefault(c => c.Type == "oid" || c.Type == "http://schemas.microsoft.com/identity/claims/objectidentifier")?.Value;
            return string.IsNullOrEmpty(objectId) ? Guid.Empty : Guid.Parse(objectId);
        }

        /// <summary>
        /// Role from the Azure AD B2C custom attribute "Role" (application claim <c>extension_Role</c>).
        /// Only used to take over the roles of existing accounts into the database; goes away with the
        /// switch to Microsoft Entra External ID (#244).
        /// </summary>
        public static Role B2cRole(this IEnumerable<Claim> claims)
        {
            var value = claims.FirstOrDefault(c => c.Type == "extension_Role")?.Value;
            return Enum.TryParse<Role>(value, out var role)
                ? role & (Role.User | Role.SuperUser | Role.Admin)
                : Role.None;
        }

        public static string FirstEmail(this IEnumerable<Claim> claims)
        {
            var emails = claims.FirstOrDefault(c => c.Type == "emails")?.Value ?? "[]";
            var hasSingleEmail = !(emails.Trim().StartsWith('[') && emails.Trim().EndsWith(']'));
            return hasSingleEmail 
                ? emails 
                : JsonSerializer.Deserialize<List<string>>(emails).FirstOrDefault();
        }
    }
}
