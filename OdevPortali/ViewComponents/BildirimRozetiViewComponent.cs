using Microsoft.AspNetCore.Mvc;
using OdevPortali.Extensions;
using OdevPortali.Repositories.Abstract;

namespace OdevPortali.ViewComponents;

/// <summary>
/// Menüdeki okunmamış bildirim sayısı rozeti. ViewComponent, layout gibi her sayfada görünen bir parçanın
/// kendi verisini kendisi çekmesini sağlar (controller'ların her birine bu sayıyı eklemek gerekmez).
/// Sayfa açıkken gelen yeni bildirimlerde rozet SignalR ile (canli.js) artırılır.
/// </summary>
public class BildirimRozetiViewComponent : ViewComponent
{
    private readonly IUnitOfWork _uow;

    public BildirimRozetiViewComponent(IUnitOfWork uow) => _uow = uow;

    public async Task<IViewComponentResult> InvokeAsync()
    {
        var id = UserClaimsPrincipal.GetUserId();
        var sayi = id == 0 ? 0 : await _uow.Notifications.CountAsync(n => n.UserId == id && !n.IsRead);
        return View(sayi);
    }
}
