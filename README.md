# Tienda Virtual Yantén

Tienda en línea, inventario y caja para negocios pequeños de Colombia, en una sola plataforma.

![Caja con cinco productos, el total y el cambio que se entrega al cliente](docs/capturas/portada.webp)

## Qué resuelve

Un negocio pequeño suele vender por WhatsApp, anotar en un cuaderno y contar la caja a mano. Aquí las ventas del mostrador y de internet descuentan del mismo inventario. Cada negocio activa solo lo que necesita: tallas, códigos de barras, venta por peso, vencimientos, seriales o garantía.

## Qué puede hacer

- **Tienda:** buscar, agregar sin salir de la lista y pedir sin crear cuenta. Quien tiene cuenta repite su último pedido con un toque.
- **Apariencia propia:** cada negocio elige fondo y color de acento (de una lista o cualquier color), tipo de letra, esquinas, vista en lista o cuadrícula, logo, portada, franja de anuncio e Instagram y Facebook, con vista previa en vivo. El sistema verifica el contraste (WCAG AA) y rechaza los colores que se leerían mal.
- **Caja:** lector de códigos de barras, pagos combinados, cambio, descuentos, devoluciones y cierre con conteo.
- **Inventario:** entradas con costo promedio, ajustes con motivo, proveedores, vencimientos e historial.
- **Pedidos:** apartan los productos y los liberan si nadie los confirma a tiempo.
- **Equipo:** roles de dueño, cajero y bodega.
- **Reportes:** ventas, ganancia, productos más vendidos y un CSV con impuestos para el contador.

No cobra en línea ni emite factura electrónica. Guarda los datos que pide un proveedor de facturación y entrega un comprobante que lo aclara.

## Documentación

- [Manual de usuario](docs/manual-de-usuario.md): cómo usarla según tu papel (dueño, cajero, bodega, cliente o administrador).
- [Casos de uso](docs/casos-de-uso.md): qué hace cada actor, qué pasa cuando algo falla y qué prueba lo verifica.
- [Plan de pruebas](docs/plan-de-pruebas.md): las pruebas automáticas, una lista de pruebas manuales y los criterios para aceptar un cambio.
- [Diseño](docs/superpowers/specs/2026-12-24-plataforma-tiendas-design.md): las decisiones del sistema.

![Resumen del negocio con las ventas por día en pesos y los productos por agotarse](docs/capturas/detalle.webp)

## Tecnologías

C#, ASP.NET Core MVC, SQL Server

También usa Entity Framework Core, ASP.NET Core Identity con BCrypt, xUnit y JavaScript sin librerías.

## Cómo ejecutarlo

**1. Instala** el [SDK de .NET 10](https://dotnet.microsoft.com/download/dotnet/10.0) y [SQL Server LocalDB](https://learn.microsoft.com/sql/database-engine/configure-windows/sql-server-express-localdb), que viene con Visual Studio.

**2. Ejecuta:**

```
git clone https://github.com/Nekoyanten/TiendaVirtualYanten.git
cd TiendaVirtualYanten
dotnet run --launch-profile http
```

**3. Abre** http://localhost:5027. La primera vez crea la base de datos y carga tres negocios inventados. Desde el inicio puedes entrar como dueño, cajero o bodega sin contraseña.

Para volver a los datos iniciales: `dotnet run --launch-profile http -- cargar-demo`. Solo reemplaza los tres negocios de demostración.

### Usar otro SQL Server

```
dotnet user-secrets set "ConnectionStrings:TiendaConnection" "Server=...;Database=PlataformaTiendas;..."
```

### Crear el administrador de la plataforma

Puede suspender negocios, pero no ver sus ventas ni sus clientes.

```
dotnet user-secrets set "Admin:Correo" "tu-correo"
dotnet user-secrets set "Admin:Clave" "una-clave-larga"
dotnet run --launch-profile http -- crear-admin
dotnet user-secrets remove "Admin:Clave"
```

### Correos

En desarrollo no se envían: quedan como archivos en la carpeta `correos/`. Para enviarlos, configura `Correo:Servidor`, `Correo:Puerto`, `Correo:Usuario`, `Correo:Clave` y `Correo:Desde`.

### Pruebas

```
dotnet test tests/TiendaVirtualYanten.Tests
```

Son 88: unitarias, de integración contra SQL Server real y de la aplicación completa por HTTP. Crean una base temporal en LocalDB y la borran al terminar. Para usar otro servidor, define `PRUEBAS_CONEXION` sin el nombre de la base. El detalle está en el [plan de pruebas](docs/plan-de-pruebas.md).

## Cómo está hecho

| Carpeta | Contenido |
|---|---|
| `Controllers/` y `Views/` | Tienda y cuentas |
| `Areas/Panel/` | Caja, inventario, ventas, pedidos y ajustes |
| `Areas/Plataforma/` | Administración de negocios |
| `Services/` | Reglas del negocio |
| `Data/` | Acceso a datos, separación entre negocios y migraciones |
| `tests/` | Pruebas |

- **Cada negocio ve solo lo suyo.** Un filtro se aplica a todas las consultas y las claves foráneas incluyen el negocio, así que la propia base rechaza un cruce.
- **No se vende lo que no hay.** El descuento de existencias es condicional en la base: si dos personas compran la última unidad a la vez, solo una lo logra.
- **Una venta no cambia después.** Guarda el precio, costo e impuesto del momento. Se corrige con una devolución, no editándola.
- **Repetir un envío no duplica.** Cada venta y cada pedido llevan una clave única.
- **Ninguna tienda queda ilegible.** `Services/Apariencia.cs` calcula toda la paleta a partir del fondo y el acento, corrige solos los colores derivados y entrega una hoja `/{negocio}/estilo.css` versionada. La política de seguridad prohíbe estilos en línea, por eso los colores no van en el HTML.

El diseño completo está en [`docs/superpowers/specs`](docs/superpowers/specs/2026-12-24-plataforma-tiendas-design.md).

## Decisiones y aprendizajes

<!-- Escríbelo con tus palabras: qué elegiste y por qué, qué fue difícil y qué harías distinto. -->
Por escribir.

## Estado

Funciona en local con datos de demostración. Antes de atender negocios reales falta:

- Publicarlo en un servidor con HTTPS, copias de seguridad y un correo de envío.
- Guardar las imágenes fuera del servidor si hay más de una instancia.
- Revisar con un contador y un abogado los comprobantes, los impuestos y la política de datos.

---
Nicolas Yantén · [Portafolio](https://nekoyanten.github.io)
De datos dispersos a algo con forma.
