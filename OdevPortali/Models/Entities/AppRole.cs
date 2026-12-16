using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace OdevPortali.Models.Entities;

/// <summary>Identity rolü ("AspNetRoles" tablosu). Açıklama alanı rol yönetimi sayfasında gösterilir.</summary>
public class AppRole : IdentityRole<int>
{
    public AppRole() { }
    public AppRole(string name) : base(name) { }

    [StringLength(200)]
    public string? Description { get; set; }

    public ICollection<AppUserRole> UserRoles { get; set; } = new List<AppUserRole>();
}
