using TiendaVirtualYanten.Models;
using TiendaVirtualYanten.Services;

namespace TiendaVirtualYanten.Tests;

public class CalculoTests
{
    [Theory]
    [InlineData(11_900, .19, 10_000, 1_900)]
    [InlineData(10_500, .05, 10_000, 500)]
    [InlineData(5_000, 0, 5_000, 0)]
    public void El_impuesto_sale_del_precio(int total, double tarifa, int esperadoBase, int esperadoImpuesto) =>
        Assert.Equal((esperadoBase, esperadoImpuesto), Dinero.Separar(total, (decimal)tarifa));

    [Theory]
    [InlineData(7_225, 7_250)]
    [InlineData(7_224, 7_200)]
    [InlineData(20, 0)]
    public void El_efectivo_va_a_los_50_mas_cercanos(int v, int esperado) => Assert.Equal(esperado, Dinero.ACincuenta(v));

    [Theory]
    [InlineData("899999068", 1)] // NIT público de Ecopetrol
    [InlineData("860002964", 4)] // NIT público del Banco de Bogotá
    [InlineData("12A", null)]
    public void Digito_de_verificacion(string nit, int? dv) => Assert.Equal(dv, Documentos.DigitoVerificacion(nit));

    [Fact]
    public void Pago_mixto_da_cambio_solo_del_efectivo()
    {
        var v = new Venta { Lineas = [new() { Total = 10_020 }] };
        VentaService.AplicarPagos(v, [new(MedioPago.Tarjeta, 5_000), new(MedioPago.Efectivo, 10_000)]);
        Assert.Equal((10_000m, -20m), (v.Total, v.Redondeo));
        Assert.Equal(5_000, v.Pagos.Single(p => p.Medio == MedioPago.Efectivo).Valor);
        Assert.Equal(10_000, v.Pagos.Single(p => p.Medio == MedioPago.Efectivo).Recibido);
    }

    [Fact]
    public void No_se_cobra_de_mas_con_tarjeta() =>
        Assert.Throws<ReglaException>(() => VentaService.AplicarPagos(new Venta { Lineas = [new() { Total = 100 }] }, [new(MedioPago.Tarjeta, 200)]));

    [Theory]
    [InlineData("=1+1")]
    [InlineData("+SUM(A1)")]
    [InlineData("@x")]
    [InlineData("-2+3")]
    public void El_CSV_no_ejecuta_formulas(string v) => Assert.DoesNotMatch("^\"?[=+@-]", ReporteService.Celda(v));

    [Fact]
    public void La_clave_usa_BCrypt()
    {
        var h = new HasherBcrypt();
        var hash = h.HashPassword(new(), "una-clave-larga");
        Assert.StartsWith("$2", hash);
        Assert.Equal(Microsoft.AspNetCore.Identity.PasswordVerificationResult.Failed, h.VerifyHashedPassword(new(), hash, "otra"));
        Assert.Equal(Microsoft.AspNetCore.Identity.PasswordVerificationResult.Success, h.VerifyHashedPassword(new(), hash, "una-clave-larga"));
    }

    [Theory]
    [InlineData("ab")]
    [InlineData("panel")]
    [InlineData("con espacio")]
    [InlineData("cuenta")]
    public void Enlaces_no_permitidos(string e) => Assert.Throws<ReglaException>(() => NegocioService.ValidarEnlace(e));
}
