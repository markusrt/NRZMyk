using System;
using System.Collections.Generic;
using System.Text;
using NRZMyk.Services.Interfaces;
using NRZMyk.Services.Models;

namespace NRZMyk.Services.Data.Entities
{
    public class RemoteAccount : BaseEntity, IAggregateRoot
    {
        public Guid ObjectId { get; set; }

        public string DisplayName { get; set; }

        public string Email { get; set; }

        public string Country { get; set; }

        public string City { get; set; }

        public string Postalcode { get; set; }

        public string Street { get; set; }

        public int? OrganizationId { get; set; }

        public Organization Organization { get; set; }

        /// <summary>
        /// Roles granted beyond the organization assignment, such as SuperUser and Admin.
        /// <c>null</c> until the role of an existing Azure AD B2C account was taken over on its next sign-in.
        /// </summary>
        public Role? Role { get; set; }
    }
}
