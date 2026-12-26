using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TiendaVirtualYanten.Data;

namespace TiendaVirtualYanten.Controllers;

public class HomeController(TiendaContext db, IConfiguration config) : ControladorBase
{
    [HttpGet("/")]
    public async Task<IActionResult> Index()
    {
        ViewBag.Demo = config.GetValue<bool>("Demo:Activa");
        return View(await db.Negocios.AsNoTracking().Where(n => n.EsDemo).OrderBy(n => n.Id).ToListAsync());
    }

    [HttpGet("/privacidad")]
    public IActionResult Privacidad() => View();

    [Route("/error/{codigo:int}"), IgnoreAntiforgeryToken]
    public IActionResult Error(int codigo) => View(codigo);
}
