namespace OdevPortali.Models.Entities;

/// <summary>
/// Repository'nin çalışabilmesi için her entity'de bulunması gereken tek şey: Id.
/// BaseEntity bunu uygular; AppUser ise Id'yi Identity'nin IdentityUser&lt;int&gt; sınıfından alır.
/// </summary>
public interface IEntity
{
    int Id { get; }
}
