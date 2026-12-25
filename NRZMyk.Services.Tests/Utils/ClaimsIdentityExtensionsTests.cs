using System.Linq;
using System.Security.Claims;
using FluentAssertions;
using NRZMyk.Services.Data.Entities;
using NRZMyk.Services.Models;
using NRZMyk.Services.Utils;
using NUnit.Framework;

namespace NRZMyk.Services.Tests.Utils
{
    public class ClaimsIdentityExtensionsTests
    {
        [TestCase(null, null, new[] { "Guest" })]
        [TestCase(Role.None, null, new[] { "Guest" })]
        [TestCase(Role.None, 1, new[] { "User" })]
        [TestCase(Role.Guest, 1, new[] { "User" })]
        [TestCase(Role.SuperUser, null, new[] { "SuperUser" })]
        [TestCase(Role.Admin, 1, new[] { "User", "Admin" })]
        [TestCase(Role.SuperUser | Role.Admin, 1, new[] { "User", "SuperUser", "Admin" })]
        public void AddRoleClaims_AddsStoredRolesAndUserForAssignedOrganization(Role? storedRole, int? organizationId, string[] expectedRoles)
        {
            var account = new RemoteAccount { Role = storedRole, OrganizationId = organizationId };
            var identity = new ClaimsIdentity();

            identity.AddRoleClaims(account.EffectiveRole());

            identity.Claims.Where(c => c.Type == System.Security.Claims.ClaimTypes.Role).Select(c => c.Value)
                .Should().BeEquivalentTo(expectedRoles);
        }
    }
}
