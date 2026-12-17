
using Domain.Entities;
using Microsoft.AspNetCore.Identity;

namespace DataAccess.Identity;

public class ApplicationUser : IdentityUser
{
    public int? OrganizationId { get; set; }

    public Organization? Organization { get; set; }
}
