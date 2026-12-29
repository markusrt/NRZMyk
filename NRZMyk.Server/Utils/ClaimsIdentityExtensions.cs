using System.Security.Claims;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.DependencyInjection;
using NRZMyk.Services.Data.Entities;
using NRZMyk.Services.Interfaces;
using NRZMyk.Services.Models;
using NRZMyk.Services.Specifications;
using NRZMyk.Services.Utils;
using ClaimTypes = NRZMyk.Services.Models.ClaimTypes;

namespace NRZMyk.Server.Utils
{
    public static class ClaimsIdentityExtensions
    {
        /// <summary>Adds the organization and the role claims of the signed-in user's account from the database.</summary>
        public static async Task AddClaimsFromAccount(this ClaimsIdentity identity, TokenValidatedContext context)
        {
            var objectId = identity.Claims.ObjectId();
            var accountRepository = context.HttpContext.RequestServices.GetRequiredService<IAsyncRepository<RemoteAccount>>();
            var account = await accountRepository.FirstOrDefaultAsync(new RemoteAccountByObjectIdSpecification(objectId)).ConfigureAwait(false);
            if (account?.OrganizationId != null)
            {
                identity.AddClaim(new Claim(ClaimTypes.Organization, account.OrganizationId.ToString()));
            }
            identity.AddRoleClaims(account?.EffectiveRole() ?? Role.Guest);
        }
    }
}
