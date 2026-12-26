using Microsoft.EntityFrameworkCore;
using TiendaVirtualYanten.Data;
using TiendaVirtualYanten.Models;

namespace TiendaVirtualYanten.Services;

/// <summary>Cada cinco minutos libera pedidos vencidos y, de noche, reinicia la demostración.</summary>
public class Tareas(IServiceScopeFactory fabrica, IConfiguration config, ILogger<Tareas> registro) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken ct)
    {
        var dia = Formato.Hoy;
        using var reloj = new PeriodicTimer(TimeSpan.FromMinutes(5));
        do
        {
            try
            {
                await VencerPedidosAsync(fabrica);
                if (config.GetValue<bool>("Demo:ReiniciarCadaNoche") && Formato.Hoy != dia)
                {
                    using var ambito = fabrica.CreateScope();
                    await ambito.ServiceProvider.GetRequiredService<DemoService>().ReiniciarAsync();
                }
                dia = Formato.Hoy;
            }
            catch (Exception e) when (e is not OperationCanceledException) { registro.LogError(e, "Falló una tarea programada"); }
        } while (await reloj.WaitForNextTickAsync(ct));
    }

    public static async Task<int> VencerPedidosAsync(IServiceScopeFactory fabrica)
    {
        List<(int Id, int NegocioId)> vencidos;
        using (var a = fabrica.CreateScope())
        {
            var db = a.ServiceProvider.GetRequiredService<TiendaContext>();
            vencidos = (await db.Pedidos.IgnoreQueryFilters().Where(p => p.Estado == EstadoPedido.Nuevo && !p.Pagado && p.VenceEn <= DateTime.UtcNow)
                .Select(p => new { p.Id, p.NegocioId }).Take(200).ToListAsync()).Select(p => (p.Id, p.NegocioId)).ToList();
        }
        foreach (var (id, negocioId) in vencidos)
        {
            using var a = fabrica.CreateScope();
            var db = a.ServiceProvider.GetRequiredService<TiendaContext>();
            a.ServiceProvider.GetRequiredService<NegocioActual>().Usar(await db.Negocios.FirstAsync(n => n.Id == negocioId));
            await a.ServiceProvider.GetRequiredService<PedidoService>().VencerAsync(id);
        }
        return vencidos.Count;
    }
}
