using System.Net.Http.Json;
using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Components.WebAssembly.Authentication;
using Microsoft.AspNetCore.Components.WebAssembly.Authentication.Internal;
using NRZMyk.Services.Models;
using NRZMyk.Services.Utils;

namespace NRZMyk.Client
{
    public class CustomUserFactory : AccountClaimsPrincipalFactory<RemoteUserAccount>
    {
        private readonly ILogger<CustomUserFactory> _logger;
        private readonly IHttpClientFactory _clientFactory;

        public CustomUserFactory(IAccessTokenProviderAccessor accessor, IHttpClientFactory clientFactory, ILogger<CustomUserFactory> logger)
            : base(accessor)
        {
            _clientFactory = clientFactory;
            _logger = logger;
        }

        public override async ValueTask<ClaimsPrincipal> CreateUserAsync(
            RemoteUserAccount account,
            RemoteAuthenticationUserOptions options)
        {
            var initialUser = await base.CreateUserAsync(account, options).ConfigureAwait(true);
            var token = await TokenProvider.RequestAccessToken().ConfigureAwait(true);
            var tokenStatus = token.Status;

            if (initialUser.Identity is not ClaimsIdentity userIdentity 
                || tokenStatus != AccessTokenResultStatus.Success
                || !userIdentity.IsAuthenticated)
            {
                return initialUser;
            }

            _logger.LogInformation("Connecting logged in user");
            
            // Without a connected account, the user only gets the guest role
            var role = Role.Guest;
            try
            {
                var client = _clientFactory.CreateClient("NRZMyk.ServerAPI");
                var response = await client.GetAsync("api/user/connect").ConfigureAwait(true);
                if (response.IsSuccessStatusCode)
                {
                    var connectedAccount =
                        await response.Content.ReadFromJsonAsync<ConnectedAccount>().ConfigureAwait(true);

                    if (connectedAccount != null)
                    {
                        role = connectedAccount.Account.EffectiveRole();
                        _logger.LogInformation("Connect success, {DisplayName}, Role={Role}", connectedAccount.Account.DisplayName, role);
                    }
                    else
                    {
                        _logger.LogError("Failed to connect account as it deserialized as 'null'");
                    }
                }
                else
                {
                    _logger.LogError("Connect API request failed with status code: {StatusCode}", response.StatusCode);
                }
            }
            catch (Exception exception)
            {
                _logger.LogError(exception, "Connect API request failed: {ErrorMessage}", exception.Message);
            }

            userIdentity.AddRoleClaims(role);

            return initialUser;
        }
    }
}