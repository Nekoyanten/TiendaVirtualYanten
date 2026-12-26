using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.EntityFrameworkCore;
using TiendaVirtualYanten.Controllers;
using TiendaVirtualYanten.Data;
using TiendaVirtualYanten.Services;

namespace TiendaVirtualYanten.Areas.Plataforma.Controllers;

/// <summary>Administra negocios sin acceder a sus ventas ni clientes.</summary>
[Area("Plataforma"), Authorize]
public class PlataformaController(TiendaContext db) : ControladorBase
{
    public override async Task OnActionExecutionAsync(ActionExecutingContext c, ActionExecutionDelegate siguiente)
    {
        var id = UsuarioId;
        if (await db.Users.AnyAsync(u => u.Id == id && u.EsAdminPlataforma)) await siguiente();
        else c.Result = NotFound();
    }

    [HttpGet("/plataforma")]
    public async Task<IActionResult> Index() => View(await db.Negocios.AsNoTracking().OrderByDescending(n => n.Id).ToListAsync());

    [HttpPost("/plataforma/{id:int}/suspender")]
    public async Task<IActionResult> Suspender(int id, bool suspender)
    {
        await db.Negocios.Where(n => n.Id == id).ExecuteUpdateAsync(s => s.SetProperty(n => n.Suspendido, suspender));
        Avisar(suspender ? "Negocio suspendido." : "Negocio reactivado.");
        return RedirectToAction("Index");
    }
}
