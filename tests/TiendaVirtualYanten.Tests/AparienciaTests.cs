using TiendaVirtualYanten.Services;

namespace TiendaVirtualYanten.Tests;

/// <summary>Ningún color que elija el dueño puede dejar la tienda ilegible.</summary>
public class AparienciaTests
{
    [Theory]
    [InlineData("#000000", "#ffffff", 21)]
    [InlineData("#ffffff", "#ffffff", 1)]
    [InlineData("#767676", "#ffffff", 4.54)]
    public void El_contraste_sigue_la_formula_WCAG(string a, string b, double esperado) =>
        Assert.Equal(esperado, Apariencia.Contraste(a, b), 2);

    public static TheoryData<string, string> Combinaciones()
    {
        var d = new TheoryData<string, string>();
        foreach (var fondo in new[] { "oscuro", "claro" })
            foreach (var acento in Apariencia.Acentos.Keys) d.Add(fondo, acento);
        return d;
    }

    [Theory, MemberData(nameof(Combinaciones))]
    public void Los_acentos_de_la_lista_se_leen_en_ambos_fondos(string fondo, string acento)
    {
        var e = Apariencia.Calcular(fondo, null, acento, null);
        Assert.Empty(e.Problemas);
        Assert.True(Apariencia.Contraste(e.Colores["acento"], e.Colores["fondo"]) >= Apariencia.MinimoTexto);
    }

    // Negro, blanco, el gris más difícil, colores saturados y tonos que usaría una tienda
    [Theory]
    [InlineData("#000000")] [InlineData("#ffffff")] [InlineData("#777777")] [InlineData("#808080")]
    [InlineData("#ff0000")] [InlineData("#00ff00")] [InlineData("#0000ff")] [InlineData("#ffff00")]
    [InlineData("#f6efe6")] [InlineData("#0d1220")] [InlineData("#5b2a86")] [InlineData("#e07a5f")]
    public void Con_un_fondo_propio_todo_el_texto_se_lee(string fondo)
    {
        foreach (var acento in Apariencia.Acentos.Keys)
        {
            var e = Apariencia.Calcular("propio", fondo, acento, null);
            var c = e.Colores;
            Assert.Empty(e.Problemas);
            foreach (var k in new[] { "texto", "claro", "suave", "acento", "rojo", "verde", "ambar" })
                Assert.True(Apariencia.Contraste(c[k], c["fondo"]) >= Apariencia.MinimoTexto, $"{k} sobre {fondo} con {acento}: {Apariencia.Contraste(c[k], c["fondo"]):0.00}");
            Assert.True(Apariencia.Contraste(c["claro"], c["profundo"]) >= Apariencia.MinimoTexto, $"barra superior sobre {fondo}");
            Assert.True(Apariencia.Contraste(c["borde"], c["fondo"]) >= Apariencia.MinimoBorde, $"borde de campos sobre {fondo}");
        }
    }

    [Fact]
    public void El_tema_se_deduce_del_fondo_propio()
    {
        Assert.True(Apariencia.Calcular("propio", "#f6efe6", "turquesa", null).Claro);
        Assert.False(Apariencia.Calcular("propio", "#0d1220", "turquesa", null).Claro);
    }

    [Fact]
    public void Un_acento_propio_ilegible_se_rechaza_con_un_mensaje_claro()
    {
        var e = Apariencia.Calcular("claro", null, "propio", "#ffff00");
        var problema = Assert.Single(e.Problemas);
        Assert.Contains("4,5", problema);
        Assert.Contains("más oscuro", problema);
        Assert.Empty(Apariencia.Calcular("claro", null, "propio", "#1d56a8").Problemas);
    }

    [Theory]
    [InlineData("propio", "rojo", "turquesa", null)]
    [InlineData("propio", "#12345", "turquesa", null)]
    [InlineData("oscuro", null, "propio", "javascript:")]
    [InlineData("oscuro", null, "fucsia", null)]
    [InlineData("rayado", null, "turquesa", null)]
    public void Los_valores_que_no_son_colores_se_rechazan(string fondo, string? colorFondo, string acento, string? colorAcento)
    {
        var e = Apariencia.Calcular(fondo, colorFondo, acento, colorAcento);
        Assert.NotEmpty(e.Problemas);
        // Aun con datos malos, la hoja generada solo contiene colores válidos
        Assert.All(e.Colores.Values, v => Assert.True(Apariencia.EsColor(v)));
    }

    [Fact]
    public void La_version_de_la_hoja_cambia_solo_si_cambian_los_colores()
    {
        var a = Apariencia.Calcular("propio", "#f6efe6", "azul", null);
        Assert.Equal(a.Version, Apariencia.Calcular("propio", "#F6EFE6", "azul", null).Version);
        Assert.NotEqual(a.Version, Apariencia.Calcular("propio", "#f6efe7", "azul", null).Version);
        Assert.StartsWith(":root{color-scheme:light;--fondo:#f6efe6", a.Css);
    }
}
