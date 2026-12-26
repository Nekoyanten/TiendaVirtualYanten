using System.Globalization;
using TiendaVirtualYanten.Models;

namespace TiendaVirtualYanten.Services;

/// <summary>Reglas de dinero: pesos enteros por línea, efectivo a los $50 más cercanos.</summary>
public static class Dinero
{
    public static decimal APeso(decimal v) => Math.Round(v, 0, MidpointRounding.AwayFromZero);
    public static decimal ACincuenta(decimal v) => Math.Round(v / 50, 0, MidpointRounding.AwayFromZero) * 50;

    public static decimal Tarifa(Impuesto i) => i switch
    {
        Impuesto.Iva5 => .05m, Impuesto.Iva19 => .19m, Impuesto.Consumo8 => .08m, _ => 0
    };

    /// <summary>Los precios incluyen el impuesto; esto lo separa de la base.</summary>
    public static (decimal Base, decimal Impuesto) Separar(decimal total, decimal tarifa)
    {
        var b = Math.Round(total / (1 + tarifa), 2, MidpointRounding.AwayFromZero);
        return (b, total - b);
    }
}

public static class Formato
{
    private static readonly NumberFormatInfo Co = new()
    {
        NumberGroupSeparator = ".", NumberDecimalSeparator = ",", NegativeSign = "−"
    };
    private static readonly string[] Meses =
        ["ene", "feb", "mar", "abr", "may", "jun", "jul", "ago", "sep", "oct", "nov", "dic"];

    // Colombia no cambia de hora: siempre UTC-5
    public static DateTime HoraColombia(DateTime utc) => utc.AddHours(-5);
    public static DateOnly Hoy => DateOnly.FromDateTime(HoraColombia(DateTime.UtcNow));
    public static DateTime InicioUtc(DateOnly dia) => dia.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc).AddHours(5);

    public static string Pesos(decimal v) => (v < 0 ? "−$" : "$") + Math.Abs(v).ToString("#,##0.##", Co);
    public static string Cantidad(decimal v) => v.ToString("#,##0.###", Co);
    public static string Cantidad(decimal v, string medida) => Cantidad(v) + (medida == "" ? "" : " " + medida);
    public static string Porcentaje(decimal v) => (v * 100).ToString("0.##", Co) + " %";
    public static string Dia(DateOnly d) => $"{d.Day} {Meses[d.Month - 1]} {d.Year}";
    public static string Dia(DateTime utc) => Dia(DateOnly.FromDateTime(HoraColombia(utc)));
    public static string Momento(DateTime utc) => $"{Dia(utc)}, {HoraColombia(utc):HH:mm}";

    public static string Texto(this Impuesto i) => i switch
    {
        Impuesto.Excluido => "Excluido de IVA", Impuesto.Exento => "Exento (0 %)", Impuesto.Iva5 => "IVA 5 %",
        Impuesto.Iva19 => "IVA 19 %", _ => "Impuesto al consumo 8 %"
    };
    public static string Texto(this Rol r) => r == Rol.Dueno ? "Dueño" : r.ToString();
    public static string Texto(this TipoNegocio t) => t switch
    {
        TipoNegocio.Ropa => "Ropa o calzado", TipoNegocio.Barrio => "Tienda de barrio",
        TipoNegocio.Tecnologia => "Tecnología", _ => "Otro"
    };
    public static string Texto(this TipoMovimiento t) => t switch
    {
        TipoMovimiento.Devolucion => "Devolución", TipoMovimiento.Sobrante => "Sobrante en conteo",
        TipoMovimiento.Faltante => "Faltante en conteo", TipoMovimiento.Dano => "Daño",
        TipoMovimiento.Perdida => "Pérdida", _ => t.ToString()
    };
    public static string Texto(this Pedido p) => p.Estado == EstadoPedido.Listo
        ? (p.EsDomicilio ? "En camino" : "Listo para recoger") : p.Estado.ToString();
}

public static class Documentos
{
    public static readonly (string Codigo, string Nombre)[] Tipos =
        [("CC", "Cédula de ciudadanía"), ("NIT", "NIT"), ("CE", "Cédula de extranjería"), ("PA", "Pasaporte")];

    /// <summary>Dígito de verificación del NIT (módulo 11 con los pesos de la DIAN).</summary>
    public static int? DigitoVerificacion(string nit)
    {
        if (nit.Length is 0 or > 15 || !nit.All(char.IsAsciiDigit)) return null;
        int[] pesos = [3, 7, 13, 17, 19, 23, 29, 37, 41, 43, 47, 53, 59, 67, 71];
        var r = nit.Reverse().Select((c, i) => (c - '0') * pesos[i]).Sum() % 11;
        return r > 1 ? 11 - r : r;
    }

    public static string Mostrar(string tipo, string numero) =>
        numero == "" ? "Sin documento" : tipo == "NIT" ? $"NIT {numero}-{DigitoVerificacion(numero)}" : $"{tipo} {numero}";
}
