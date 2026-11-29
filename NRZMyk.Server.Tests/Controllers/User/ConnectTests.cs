using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using AutoMapper;
using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using NRZMyk.Mocks.TestUtils;
using NRZMyk.Server.Controllers.Account;
using NRZMyk.Services.Data.Entities;
using NRZMyk.Services.Interfaces;
using NRZMyk.Services.Models;
using NRZMyk.Services.Services;
using NRZMyk.Services.Specifications;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using NUnit.Framework;

namespace NRZMyk.Server.Tests.Controllers.User
{
    public class ConnectTests
    {
        [Test]
        public async Task WhenConnectedWithoutAssignedOrganization_ReturnsNewAuthenticatedUserAsGuest()
        {
            var user = new ClaimsPrincipal();
            var sut = CreateSut(user, out var repository, out var mapper, out _);
            var mappedAccount = new RemoteAccount {DisplayName = "Jane Doe"};
            var storedAccount = new RemoteAccount {Id = 123, DisplayName = "Jane Doe"};
            mapper.Map<RemoteAccount>(user).Returns(mappedAccount);
            repository.AddAsync(mappedAccount).Returns(storedAccount);

            var action = await sut.HandleAsync().ConfigureAwait(true);

            mapper.Received(1).Map<RemoteAccount>(user);
            await repository.Received(1).AddAsync(mappedAccount).ConfigureAwait(true);
            var connectedAccount = action.Value.Should().BeOfType<ConnectedAccount>().Subject;
            connectedAccount.Account.Should().Be(storedAccount);
            connectedAccount.IsGuest.Should().BeTrue();
        }

        [Test]
        public async Task WhenConnectedWithoutAssignedOrganization_SendsEmailNotification()
        {
            var user = new ClaimsPrincipal();
            var sut = CreateSut(user, out var repository, out var mapper, out var emailNotificationService);
            var mappedAccount = new RemoteAccount { DisplayName = "Jane Doe", City = "New York", Email = "jane.doe@doyouknowthedoes.com"};
            var storedAccount = new RemoteAccount { Id = 123, DisplayName = "Jane Doe", City = "New York", Email = "jane.doe@doyouknowthedoes.com" };
            mapper.Map<RemoteAccount>(user).Returns(mappedAccount);
            repository.AddAsync(mappedAccount).Returns(storedAccount);

            await sut.HandleAsync().ConfigureAwait(true);

            await emailNotificationService.Received(1)
                .NotifyNewUserRegistered("Jane Doe", "jane.doe@doyouknowthedoes.com", "New York");
        }


        [Test]
        public async Task WhenConnectedWithAssignedOrganization_ReturnsNewAuthenticatedUserAsUser()
        {
            var user = new ClaimsPrincipal();
            var sut = CreateSut(user, out var repository, out var mapper, out _);
            var mappedAccount = new RemoteAccount {DisplayName = "Jane Doe"};
            var storedAccount = new RemoteAccount {Id = 123, DisplayName = "Jane Doe", OrganizationId = 12};
            mapper.Map<RemoteAccount>(user).Returns(mappedAccount);
            repository.AddAsync(mappedAccount).Returns(storedAccount);

            var action = await sut.HandleAsync().ConfigureAwait(true);

            mapper.Received(1).Map<RemoteAccount>(user);
            await repository.Received(1).AddAsync(mappedAccount).ConfigureAwait(true);
            var connectedAccount = action.Value.Should().BeOfType<ConnectedAccount>().Subject;
            connectedAccount.Account.Should().Be(storedAccount);
            connectedAccount.IsGuest.Should().BeFalse();
        }
        [Test]
        public async Task WhenConnected_UpdatesExistingUserDetails()
        {
            var user = new ClaimsPrincipal();
            var sut = CreateSut(user, out var repository, out var mapper, out _);
            var mappedAccount = new RemoteAccount {DisplayName = "Jane Doe", Street = "Long Road 1000233", ObjectId = Guid.NewGuid()};
            var existingAccount = new RemoteAccount {Id = 123, DisplayName = "Jane Doe"};
            mapper.Map<RemoteAccount>(user).Returns(mappedAccount);
            repository.FirstOrDefaultAsync(Arg.Is<RemoteAccountByObjectIdSpecification>(s => s.ObjectId == mappedAccount.ObjectId)).Returns(existingAccount);
            mapper.When(m => m.Map(user, existingAccount)).Do(info => info.Arg<RemoteAccount>().Street = "Long Road 1000233");

            var action = await sut.HandleAsync().ConfigureAwait(true);

            mapper.Received(1).Map(user, existingAccount);
            await repository.Received(1).UpdateAsync(existingAccount).ConfigureAwait(true);
            var connectedAccount = action.Value.Should().BeOfType<ConnectedAccount>().Subject;
            connectedAccount.Account.Should().Be(existingAccount);
            connectedAccount.IsGuest.Should().BeTrue();
        }

        [Test]
        public async Task WhenNewUserConnects_TakesOverRoleFromB2c()
        {
            var user = UserWithB2cRole("12");
            var sut = CreateSut(user, out var repository, out var mapper, out _);
            var mappedAccount = new RemoteAccount {DisplayName = "Jane Doe"};
            mapper.Map<RemoteAccount>(user).Returns(mappedAccount);
            repository.AddAsync(mappedAccount).Returns(mappedAccount);

            await sut.HandleAsync().ConfigureAwait(true);

            await repository.Received(1).AddAsync(Arg.Is<RemoteAccount>(a => a.Role == (Role.SuperUser | Role.Admin)))
                .ConfigureAwait(true);
        }

        [Test]
        public async Task WhenExistingUserWithoutStoredRoleConnects_TakesOverRoleFromB2c()
        {
            var user = UserWithB2cRole("8");
            var sut = CreateSut(user, out var repository, out var mapper, out _);
            var existingAccount = new RemoteAccount {Id = 123, DisplayName = "Jane Doe", Role = null};
            mapper.Map<RemoteAccount>(user).Returns(new RemoteAccount());
            repository.FirstOrDefaultAsync(Arg.Any<RemoteAccountByObjectIdSpecification>()).Returns(existingAccount);

            var action = await sut.HandleAsync().ConfigureAwait(true);

            await repository.Received(1).UpdateAsync(Arg.Is<RemoteAccount>(a => a.Role == Role.Admin)).ConfigureAwait(true);
            action.Value.Account.Role.Should().Be(Role.Admin);
        }

        [Test]
        public async Task WhenExistingUserWithStoredRoleConnects_KeepsRoleFromDatabase()
        {
            var user = UserWithB2cRole("8");
            var sut = CreateSut(user, out var repository, out var mapper, out _);
            var existingAccount = new RemoteAccount {Id = 123, DisplayName = "Jane Doe", Role = Role.None};
            mapper.Map<RemoteAccount>(user).Returns(new RemoteAccount());
            repository.FirstOrDefaultAsync(Arg.Any<RemoteAccountByObjectIdSpecification>()).Returns(existingAccount);

            var action = await sut.HandleAsync().ConfigureAwait(true);

            await repository.Received(1).UpdateAsync(Arg.Is<RemoteAccount>(a => a.Role == Role.None)).ConfigureAwait(true);
            action.Value.Account.Role.Should().Be(Role.None);
        }

        [TestCase(null, Role.None)]
        [TestCase("invalid", Role.None)]
        [TestCase("1", Role.None)]
        [TestCase("6", Role.User | Role.SuperUser)]
        public async Task WhenNewUserConnects_StoresOnlyUserSuperUserAndAdminFlagsFromB2c(string b2cRole, Role expectedRole)
        {
            var user = UserWithB2cRole(b2cRole);
            var sut = CreateSut(user, out var repository, out var mapper, out _);
            var mappedAccount = new RemoteAccount {DisplayName = "Jane Doe"};
            mapper.Map<RemoteAccount>(user).Returns(mappedAccount);
            repository.AddAsync(mappedAccount).Returns(mappedAccount);

            await sut.HandleAsync().ConfigureAwait(true);

            await repository.Received(1).AddAsync(Arg.Is<RemoteAccount>(a => a.Role == expectedRole)).ConfigureAwait(true);
        }

        private static ClaimsPrincipal UserWithB2cRole(string role) =>
            new(new ClaimsIdentity(role == null ? [] : [new Claim("extension_Role", role)]));

        [Test]
        public async Task WhenAutoMapperThrowsOnConnect_FallsBackToClaimsConverter()
        {
            var objectId = Guid.NewGuid();
            var user = new ClaimsPrincipal(new ClaimsIdentity(new Dictionary<string, string>
            {
                { "oid", objectId.ToString() },
                { "name", "Jane Doe" },
                { "streetAddress", "Long Road 123" },
                { "city", "Big City" },
                { "postalCode", "12345" },
                { "country", "Germany" },
                { "emails", "[\"jane.doe@great-email-provider.com\"]" }
            }.Select(c => new Claim(c.Key, c.Value))));

            var sut = CreateSut(user, out var repository, out var mapper, out _);
            mapper.Map<RemoteAccount>(user)
                .Throws(new AutoMapperMappingException("Mapping failed", new InvalidOperationException()));
            repository.AddAsync(Arg.Any<RemoteAccount>())
                .Returns(callInfo => callInfo.Arg<RemoteAccount>());

            var action = await sut.HandleAsync();

            var connectedAccount = action.Value.Should().BeOfType<ConnectedAccount>().Subject;
            connectedAccount.Account.ObjectId.Should().Be(objectId);
            connectedAccount.Account.DisplayName.Should().Be("Jane Doe");
            connectedAccount.Account.Email.Should().Be("jane.doe@great-email-provider.com");
            connectedAccount.IsGuest.Should().BeTrue();
        }

        private static Connect CreateSut(ClaimsPrincipal user,
            out IAsyncRepository<RemoteAccount> accountRepository, out IMapper map, out IEmailNotificationService emailNotificationService)
        {
            accountRepository = Substitute.For<IAsyncRepository<RemoteAccount>>();
            map = Substitute.For<IMapper>();
            emailNotificationService = Substitute.For<IEmailNotificationService>();
            return new Connect(accountRepository, map, emailNotificationService)
            {
                ControllerContext = new MockControllerContext("/api/connect/user", user:user)
            };
        }
    }
}
