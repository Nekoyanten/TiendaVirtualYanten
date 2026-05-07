using Microsoft.AspNetCore.Mvc;
using TiendaVirtualYanten.Data;
using TiendaVirtualYanten.Helpers;
using TiendaVirtualYanten.Models;

namespace TiendaVirtualYanten.Controllers
{
    public class CarritoController : Controller
    {
        private readonly TiendaContext _context;

        public CarritoController(TiendaContext context)
        {
            _context = context;
        }

        public IActionResult Index()
        {
            var carrito = CarritoHelper.Obtener(HttpContext.Session);
            return View(carrito);
        }

        // Agregar — responde JSON para el toast
        [HttpPost]
        public IActionResult Agregar(int productoId, int cantidad = 1)
        {
            var producto = _context.Productos.Find(productoId);
            if (producto == null)
                return Json(new { ok = false, mensaje = "Producto no encontrado." });

            if (!producto.TieneStock())
                return Json(new { ok = false, mensaje = "Este producto está agotado." });

            // Ver cuánto hay ya en el carrito
            var carrito = CarritoHelper.Obtener(HttpContext.Session);
            var enCarrito = carrito.Items.FirstOrDefault(i => i.ProductoId == productoId)?.Cantidad ?? 0;
            var disponible = producto.Stock - enCarrito;

            if (disponible <= 0)
                return Json(new { ok = false, mensaje = $"Ya tienes el máximo disponible ({producto.Stock}) en tu carrito." });

            if (cantidad < 1) cantidad = 1;
            if (cantidad > disponible) cantidad = disponible;

            CarritoHelper.Agregar(HttpContext.Session, new CarritoItem
            {
                ProductoId = producto.Id,
                Nombre = producto.Nombre,
                Precio = producto.Precio,
                Cantidad = cantidad,
                ImagenUrl = producto.ImagenUrl
            });

            var total = CarritoHelper.Obtener(HttpContext.Session).TotalItems;
            return Json(new { ok = true, mensaje = $"'{producto.Nombre}' agregado al carrito.", total });
        }

        [HttpPost]
        public IActionResult Quitar(int productoId)
        {
            CarritoHelper.Quitar(HttpContext.Session, productoId);
            return RedirectToAction("Index");
        }

        [HttpPost]
        public IActionResult Vaciar()
        {
            CarritoHelper.Vaciar(HttpContext.Session);
            return RedirectToAction("Index");
        }

        [HttpPost]
        public IActionResult ActualizarCantidad(int productoId, int cantidad)
        {
            var producto = _context.Productos.Find(productoId);
            if (producto == null) return RedirectToAction("Index");

            var carrito = CarritoHelper.Obtener(HttpContext.Session);
            var item = carrito.Items.FirstOrDefault(i => i.ProductoId == productoId);

            if (item != null)
            {
                if (cantidad <= 0)
                    carrito.Items.Remove(item);
                else
                    // Nunca puede superar el stock real de la BD
                    item.Cantidad = Math.Min(cantidad, producto.Stock);

                CarritoHelper.Guardar(HttpContext.Session, carrito);
            }
            return RedirectToAction("Index");
        }

        // Finalizar compra — descuenta stock
        [HttpPost]
        public IActionResult FinalizarCompra()
        {
            var carrito = CarritoHelper.Obtener(HttpContext.Session);
            if (!carrito.Items.Any())
            {
                TempData["Error"] = "Tu carrito está vacío.";
                return RedirectToAction("Index");
            }

            // Validar stock antes de procesar
            foreach (var item in carrito.Items)
            {
                var producto = _context.Productos.Find(item.ProductoId);
                if (producto == null || producto.Stock < item.Cantidad)
                {
                    TempData["Error"] = $"Stock insuficiente para '{item.Nombre}'. Solo quedan {producto?.Stock ?? 0} unidades.";
                    return RedirectToAction("Index");
                }
            }

            // Descontar stock
            foreach (var item in carrito.Items)
            {
                var producto = _context.Productos.Find(item.ProductoId);
                if (producto != null)
                    producto.Stock -= item.Cantidad;
            }

            _context.SaveChanges();
            CarritoHelper.Vaciar(HttpContext.Session);

            TempData["Exito"] = "¡Compra realizada con éxito! Tu pedido está en camino.";
            return RedirectToAction("Confirmacion");
        }

        public IActionResult Confirmacion()
        {
            return View();
        }
    }
}
