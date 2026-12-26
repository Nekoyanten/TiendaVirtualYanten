using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using TiendaVirtualYanten.Models;

namespace TiendaVirtualYanten.Services;

/// <summary>La paleta de una tienda, lista para usar, y lo que haya que corregir antes de guardarla.</summary>
public record EstiloCalculado(IReadOnlyDictionary<string, string> Colores, bool Claro, IReadOnlyList<string> Problemas)
{
    public string Css
    {
        get
        {
            var b = new StringBuilder(":root{color-scheme:").Append(Claro ? "light" : "dark");
            foreach (var (k, v) in Colores) b.Append(";--").Append(k).Append(':').Append(v);
            return b.Append('}').ToString();
        }
    }

    /// <summary>Cambia cuando cambia algún color, para que el navegador pida la hoja nueva.</summary>
    public string Version => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(Css)))[..10];
}

/// <summary>
/// Calcula los colores de cada tienda a partir de lo que elige el dueño.
/// Garantiza contraste AA (4,5 a 1) entre el texto y el fondo: los colores que se derivan se corrigen
/// solos, y un acento propio que no lo cumple se rechaza con un mensaje.
/// </summary>
public static class Apariencia
{
    public const double MinimoTexto = 4.5, MinimoBorde = 3;

    public static readonly (string Codigo, string Nombre)[] Fondos = [("oscuro", "Oscuro"), ("claro", "Claro"), ("propio", "Un color que yo elija")];
    public static readonly (string Codigo, string Nombre)[] Fuentes =
        [("clasica", "Clásica: títulos elegantes con serifa"), ("moderna", "Moderna: títulos gruesos sin serifa"), ("sencilla", "Sencilla: la letra del teléfono")];
    public static readonly (string Codigo, string Nombre)[] Esquinas = [("suaves", "Suaves"), ("rectas", "Rectas"), ("redondas", "Redondas")];
    public static readonly (string Codigo, string Nombre)[] Vistas =
        [("lista", "Lista: para comprar rápido"), ("cuadricula", "Cuadrícula: fotos grandes, ideal para ropa")];

    /// <summary>Acentos de la lista: un tono para fondo oscuro y otro para fondo claro.</summary>
    public static readonly IReadOnlyDictionary<string, (string Oscuro, string Claro)> Acentos = new Dictionary<string, (string, string)>
    {
        ["turquesa"] = ("#25d0ba", "#0b6e63"), ["lavanda"] = ("#d9b8ff", "#6b3fa0"), ["azul"] = ("#93c1ff", "#1d56a8"),
        ["amarillo"] = ("#f2c94c", "#7a5600"), ["coral"] = ("#ffab91", "#a63a26"), ["verde"] = ("#9bdc8a", "#2b6b35"),
    };

    private static readonly Dictionary<string, string> Oscuro = new()
    {
        ["fondo"] = "#040807", ["panel"] = "#0b1514", ["linea"] = "#1d3f3b", ["borde"] = "#47736d", ["profundo"] = "#0f4a45",
        ["acento"] = "#25d0ba", ["claro"] = "#cbede6", ["texto"] = "#dbe7e4", ["suave"] = "#93aba7",
        ["rojo"] = "#ff9a8f", ["verde"] = "#86dc9a", ["ambar"] = "#f3c566",
    };

    private static readonly Dictionary<string, string> Claro = new()
    {
        ["fondo"] = "#f8fbfa", ["panel"] = "#ffffff", ["linea"] = "#cfdedb", ["borde"] = "#6d8a85", ["profundo"] = "#d5ebe7",
        ["acento"] = "#0b6e63", ["claro"] = "#0d2b27", ["texto"] = "#1c2f2c", ["suave"] = "#4d6763",
        ["rojo"] = "#a52a1d", ["verde"] = "#24652f", ["ambar"] = "#7a5200",
    };

    public static bool EsColor(string? c) => c is { Length: 7 } && c[0] == '#' && c.Skip(1).All(Uri.IsHexDigit);
    public static bool Valido(string valor, (string Codigo, string Nombre)[] lista) => lista.Any(x => x.Codigo == valor);

    public static EstiloCalculado Calcular(Negocio n) =>
        Calcular(n.ColorFondo != null ? "propio" : n.TemaClaro ? "claro" : "oscuro", n.ColorFondo, n.Acento, n.ColorAcento);

    /// <param name="fondo">oscuro, claro o propio</param>
    /// <param name="acento">un nombre de <see cref="Acentos"/> o propio</param>
    public static EstiloCalculado Calcular(string fondo, string? colorFondo, string acento, string? colorAcento)
    {
        var problemas = new List<string>();
        Dictionary<string, string> c;
        bool claro;

        if (fondo == "propio")
        {
            if (!EsColor(colorFondo)) { problemas.Add("Elige el color del fondo."); colorFondo = Oscuro["fondo"]; }
            var f = colorFondo!.ToLowerInvariant();
            // 0,179 es donde el negro y el blanco contrastan igual sobre el fondo
            claro = Luminancia(f) > 0.179;
            var b = claro ? Claro : Oscuro;
            var texto = Contraste(b["texto"], f) >= 7 ? b["texto"] : claro ? "#000000" : "#ffffff";
            c = new(b)
            {
                ["fondo"] = f, ["texto"] = texto,
                ["claro"] = Contraste(b["claro"], f) >= 7 ? b["claro"] : texto,
                ["panel"] = Mezclar(f, texto, .05),
                ["linea"] = Mezclar(f, texto, .16),
                ["borde"] = Asegurar(Mezclar(f, texto, .4), f, MinimoBorde, texto),
                ["suave"] = Asegurar(Mezclar(texto, f, .3), f, MinimoTexto, texto),
            };
            foreach (var k in new[] { "rojo", "verde", "ambar" }) c[k] = Asegurar(b[k], f, MinimoTexto, texto);
        }
        else
        {
            if (fondo is not ("oscuro" or "claro")) problemas.Add("Elige el fondo.");
            claro = fondo == "claro";
            c = new(claro ? Claro : Oscuro);
        }

        if (acento == "propio")
        {
            if (!EsColor(colorAcento)) { problemas.Add("Elige el color de acento."); c["acento"] = Asegurar(claro ? Acentos["turquesa"].Claro : Acentos["turquesa"].Oscuro, c["fondo"], MinimoTexto, c["texto"]); }
            else
            {
                c["acento"] = colorAcento!.ToLowerInvariant();
                var r = Contraste(c["acento"], c["fondo"]);
                if (r < MinimoTexto)
                    problemas.Add($"El color de acento se lee mal sobre este fondo: su contraste es {r.ToString("0.0", CultureInfo.GetCultureInfo("es-CO"))} y el mínimo es 4,5. Prueba un tono más {(claro ? "oscuro" : "claro")}.");
            }
        }
        else
        {
            if (!Acentos.TryGetValue(acento, out var par)) { problemas.Add("Elige un color de la lista."); par = Acentos["turquesa"]; }
            // Sobre un fondo propio el tono de la lista se ajusta solo hasta leerse bien
            c["acento"] = Asegurar(claro ? par.Claro : par.Oscuro, c["fondo"], MinimoTexto, c["texto"]);
        }

        if (fondo == "propio")
        {
            // La barra superior lleva un toque del acento, sin perder la lectura del texto que va encima
            var t = .22;
            var p = Mezclar(c["fondo"], c["acento"], t);
            while (Contraste(c["claro"], p) < MinimoTexto && t > 0) p = Mezclar(c["fondo"], c["acento"], t = Math.Max(0, t - .02));
            c["profundo"] = p;
        }

        return new EstiloCalculado(c, claro, problemas);
    }

    /// <summary>Mezcla el color con otro, poco a poco, hasta que contraste lo suficiente con el fondo.</summary>
    public static string Asegurar(string color, string fondo, double minimo, string hacia)
    {
        for (var t = 0.0; t <= 1; t += .05)
        {
            var m = Mezclar(color, hacia, t);
            if (Contraste(m, fondo) >= minimo) return m;
        }
        return hacia;
    }

    public static string Mezclar(string a, string b, double t)
    {
        var (x, y) = (Rgb(a), Rgb(b));
        int Canal(int i) => (int)Math.Round(x[i] + (y[i] - x[i]) * t);
        return $"#{Canal(0):x2}{Canal(1):x2}{Canal(2):x2}";
    }

    /// <summary>Luminancia relativa según WCAG 2.1.</summary>
    public static double Luminancia(string color)
    {
        static double Lineal(int c) { var s = c / 255.0; return s <= 0.03928 ? s / 12.92 : Math.Pow((s + 0.055) / 1.055, 2.4); }
        var x = Rgb(color);
        return 0.2126 * Lineal(x[0]) + 0.7152 * Lineal(x[1]) + 0.0722 * Lineal(x[2]);
    }

    /// <summary>Contraste WCAG entre dos colores, de 1 (iguales) a 21 (negro y blanco).</summary>
    public static double Contraste(string a, string b)
    {
        var (la, lb) = (Luminancia(a), Luminancia(b));
        return (Math.Max(la, lb) + 0.05) / (Math.Min(la, lb) + 0.05);
    }

    private static int[] Rgb(string c) =>
        [Convert.ToInt32(c.Substring(1, 2), 16), Convert.ToInt32(c.Substring(3, 2), 16), Convert.ToInt32(c.Substring(5, 2), 16)];
}
