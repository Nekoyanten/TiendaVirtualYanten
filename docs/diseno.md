# Diseño: plataforma de tienda, inventario y caja para negocios pequeños

Fecha: 2026-12-24 · Estado: **pendiente de aprobación**

Las decisiones marcadas con **[P]** son propuestas de quien escribe, no algo que Nicolas haya pedido. Se pueden cambiar.

## 1. Qué es y por qué

Un servicio web con el que un negocio pequeño de Colombia monta su tienda en línea, controla su inventario y cobra en el mostrador. Se registra, dice qué vende y recibe un enlace propio, sin instalar nada.

Nace de un proyecto universitario. Debe servirle a un negocio real y ser una pieza sólida del portafolio profesional de Nicolas.

### Objetivos
- Adaptarse a distintos negocios mostrando solo lo que cada uno necesita.
- Que elegir productos y pedir sea rápido, con la seguridad resuelta en el servidor.
- Que web y mostrador compartan el mismo inventario.
- Que toda venta, pago y movimiento de inventario quede registrado.
- Guardar los datos necesarios para una futura facturación electrónica.
- Cumplir el estándar de proyectos: identidad, estructura, seguridad, demo, pruebas y README.

### Fuera de alcance por ahora
- Emitir facturas electrónicas o conectarse con la DIAN.
- Pasarelas de pago. Los pagos se reciben por fuera y el negocio los registra.
- Varias sedes por negocio, ventas fiadas, promociones, domiciliarios y aplicación móvil.
- Vender sin conexión a internet.
- Cobrar por usar la plataforma.

### Qué sería un fracaso
- Que un negocio vea o cambie datos de otro.
- Que la caja o el inventario no cuadren y no se pueda saber por qué.
- Que una tienda de barrio tenga que lidiar con tallas, seriales u opciones que no usa.
- Que alguien confunda el comprobante con una factura electrónica.

### Cómo sabremos que funciona
- Una persona nueva publica su primer producto en menos de 10 minutos.
- Un cliente pide tres productos sin variantes en menos de un minuto y en tres pantallas: lista, datos y confirmación.
- Un cajero registra una venta de tres productos con código de barras sin usar el ratón.
- Las pruebas de la sección 12 pasan en cada cambio.

## 2. Enfoques considerados

| Enfoque | A favor | En contra |
|---|---|---|
| **A. Una plataforma, una base de datos compartida. Elegido** | El negocio no instala nada; un solo sistema que mantener | Hay que aislar muy bien los datos |
| B. Una copia por negocio | Separación natural; más simple de construir | Instalar, pagar y actualizar cada copia |
| C. Una plataforma, una base de datos por negocio | Mejor aislamiento que A | Más costo y migraciones repetidas; excesivo para empezar |

Nicolas eligió una plataforma para todos. Usar una base compartida (A y no C) es **[P]**.

## 3. Tecnología y estructura

- C#, ASP.NET Core MVC, Entity Framework Core y SQL Server, como hoy.
- **[P]** Subir de .NET 8 a **.NET 10 LTS**. El soporte de .NET 8 terminó en noviembre de 2026, así que no conviene publicar sobre esa versión.
- **[P]** Conservar Bootstrap como base y aplicarle los colores y fuentes del estándar.
- La lógica de negocio sale de los controladores y pasa a servicios.

```
Controllers/        portada, cuentas y tienda pública
Areas/Panel/        inventario, caja, pedidos y ajustes del negocio
Areas/Plataforma/   administración general
Services/           reglas de ventas, inventario, caja y pedidos
Models/  Data/  Migrations/  Views/  wwwroot/
datos-demo/  docs/capturas/
tests/TiendaVirtualYanten.Tests/
```

El proyecto web queda en la raíz, según el estándar; su `.csproj` debe excluir `tests/**`.

**Migraciones [P].** Las actuales se reemplazan por una inicial nueva, porque cambia casi todo el modelo. La base local actual se vuelve a crear: **sus datos de prueba no se conservan**.

### Direcciones

| Dirección | Contenido |
|---|---|
| `/`, `/registro`, `/cuenta/...` | Presentación y cuentas |
| `/{negocio}` | Tienda pública |
| `/{negocio}/carrito`, `/{negocio}/pedido/{código}` | Compra y seguimiento |
| `/{negocio}/panel/...` | Trabajo interno |
| `/plataforma/...` | Administración general |

El enlace del negocio usa minúsculas, números y guiones, es único y no puede ser una palabra reservada (`registro`, `cuenta`, `plataforma`, `images`, etc.).

## 4. Separación entre negocios

Es la regla más importante del sistema.

1. Toda tabla propia de un negocio tiene `NegocioId`.
2. El negocio actual sale de la dirección. En el panel se verifica además que la persona pertenezca a él.
3. EF Core filtra todas las consultas por negocio. Si no hay negocio actual, no devuelven nada.
4. Al guardar, el sistema asigna `NegocioId` y rechaza cambios de otro negocio.
5. Las claves foráneas entre tablas de un negocio incluyen `NegocioId`: la base impide, por ejemplo, vender un producto ajeno.
6. Pedir un dato de otro negocio responde "no encontrado".
7. Solo los servicios de `Plataforma` y las tareas programadas pueden saltarse el filtro, de forma explícita.

## 5. Personas y permisos

**Cuentas.** ASP.NET Core Identity con BCrypt para las contraseñas (mínimo 10 caracteres, máximo 72 bytes, el límite de BCrypt). Incluye verificación de correo, recuperación de contraseña y bloqueo temporal tras 5 intentos fallidos. Una cuenta puede trabajar en varios negocios y comprar en cualquiera.

**[P]** Los roles son fijos y reemplazan al editor actual, para que el dueño no tenga que armar permisos:

| Acción | Dueño | Cajero | Bodega |
|---|:-:|:-:|:-:|
| Ajustes, equipo, costos y reportes | Sí | – | – |
| Vender, cobrar y manejar su turno | Sí | Sí | – |
| Ver turnos de otros | Sí | – | – |
| Anular o devolver | Sí | Solo ventas de su turno abierto | – |
| Atender pedidos | Sí | Sí | Preparar |
| Crear y editar productos y precios | Sí | – | – |
| Registrar entradas, con su costo, y ajustes | Sí | – | Sí |

- El dueño invita a su equipo por correo; la invitación vence en 7 días y se usa una sola vez.
- Un negocio siempre conserva al menos un dueño.
- El cliente no es un rol del panel; comprar no exige cuenta.
- Los permisos se comprueban en el servidor. Quitar a alguien tiene efecto en su siguiente acción.

**Administrador de la plataforma.** Ve la lista de negocios y puede suspenderlos o reactivarlos; no consulta sus ventas ni sus clientes. El primero se crea con `dotnet run -- crear-admin`, que toma los datos de `dotnet user-secrets` o variables de entorno. Un negocio suspendido no recibe pedidos y su panel queda en solo lectura.

## 6. Registro y adaptación

1. La persona crea su cuenta y verifica su correo.
2. Escribe el nombre del negocio, elige su enlace y qué vende.
3. El sistema activa las funciones correspondientes.
4. Agrega su primer producto y publica la tienda.

| Tipo | Funciones activadas |
|---|---|
| Ropa o calzado | Variantes |
| Tienda de barrio | Código de barras, venta por medida, vencimientos |
| Tecnología | Código de barras, seriales, garantía |
| Otro | Ninguna adicional |

Son interruptores independientes. El tipo solo elige los valores iniciales y el dueño puede cambiarlos. Una función no se puede apagar mientras haya productos que la usen; el sistema dice cuáles son.

El negocio también configura logo, acento (de una lista con contraste verificado), horario informativo, WhatsApp, medios de pago, recogida, domicilio con tarifa fija y pedido mínimo. Publicar exige un producto activo, un medio de pago y una forma de entrega.

## 7. Catálogo e inventario

**Producto:** nombre, descripción, categoría, fotos, impuesto, unidad y estado.
**Variante:** precio, código de barras, referencia y stock mínimo. Todo producto tiene al menos una; si es la única, no se muestra como variante. Se permiten hasta dos opciones, como talla y color.

- El código de barras es único dentro del negocio.
- La cantidad admite tres decimales, solo para productos por medida. El dueño define el paso, por ejemplo 0,25 kg.
- **Vencimientos:** las entradas se agrupan en lotes con fecha. Se descuenta primero el que vence antes y un lote vencido no se vende.
- **Seriales:** cada unidad tiene un serial único por producto. La caja exige elegirlo al vender. En pedidos web se elige al preparar, antes de registrar el pago.
- **Garantía:** meses por producto, impresos en el comprobante.
- Vencimientos y seriales no se combinan en un mismo producto.
- Un producto con historial se desactiva, no se borra. Una categoría con productos no se borra.

**Movimientos.** El stock solo cambia mediante uno de estos, con fecha, responsable, cantidad y origen. No se editan ni se borran; un error se corrige con otro movimiento.

- Entrada: proveedor opcional y costo por unidad
- Venta
- Devolución o anulación
- Ajuste por conteo, daño, pérdida o vencimiento, con motivo obligatorio

Cada variante guarda existencias y cantidad reservada: **disponible = existencias − reservado**. El costo se calcula por promedio ponderado y cada venta guarda el costo de ese momento.

**Nunca vender de más.** Cada venta o reserva descuenta con una actualización condicional dentro de una transacción: si no alcanza, no cambia nada y se informa cuánto queda. Las variantes se procesan en orden fijo para reducir bloqueos. La base también impide existencias negativas y reservas mayores que las existencias. Un ajuste que dejaría sin respaldo un pedido se rechaza y muestra los pedidos que hay que resolver primero.

## 8. Tienda y pedidos

```
TIENDA LAURA                       [Buscar...]
Todo · Bebidas · Aseo
Arroz 500 g      $2.800        [-] 2 [+]
Camiseta básica  $35.000       [Elegir talla]
Leche 1 L        $4.500        [Agregar]
----------------------------------------------
3 productos · $10.100                  [Pedir]
```

- Buscar, filtrar y agregar ocurre en la misma pantalla. Las variantes se eligen allí mismo.
- Los más vendidos aparecen primero. La página de detalle es opcional.
- El carrito es distinto en cada tienda y se guarda en una cookie firmada que solo contiene variantes y cantidades. Los precios siempre se leen del servidor.
- Para pedir: nombre, celular, forma de entrega, dirección si es domicilio, medio de pago y autorización de datos. Correo y datos de comprobante son opcionales.
- Si cambió un precio o no alcanza el stock, se muestra el cambio y se pide confirmar otra vez.
- Con cuenta, el cliente ve su historial y repite su último pedido con los precios actuales.
- El seguimiento usa un código imposible de adivinar. Hay un botón para escribir al WhatsApp del negocio.

**Estados:** `Nuevo → Confirmado → Listo o En camino → Entregado`. Desde cualquiera de los anteriores a Entregado puede pasar a `Cancelado`. El pago es un dato aparte: `Pendiente` o `Pagado`.

- Crear el pedido **reserva** el stock.
- Registrar el pago crea la **venta** y convierte la reserva en salida. Un pago cubre el pedido completo.
- Un pedido contra entrega puede salir sin pagar, pero solo pasa a Entregado cuando se registra el pago.
- Cancelar sin pagar libera la reserva. Si ya se pagó, exige una devolución.
- **[P]** Un pedido Nuevo que nadie atiende vence en 24 horas y libera el stock. El negocio puede elegir entre 2 y 72 horas.
- El domicilio aparece como una línea separada de la venta y no afecta el inventario.

## 9. Caja

1. **Abrir turno** con la base de efectivo. Una persona solo puede tener un turno abierto por negocio.
2. **Vender:** escanear o buscar, ajustar cantidades y cobrar. El lector funciona como teclado y todo se puede hacer sin ratón.
3. **Cobrar** con uno o varios medios: efectivo, tarjeta en datáfono propio o transferencia. El cambio solo sale del efectivo.
4. **Entregar** el comprobante impreso en 80 mm o por enlace.
5. **Cerrar:** el cajero cuenta el efectivo antes de ver lo esperado; luego el sistema muestra la diferencia y pide un motivo si existe.

`Esperado = base + ventas en efectivo + ingresos − retiros − devoluciones en efectivo`

- Ingresos y retiros llevan motivo. Un turno cerrado no se modifica.
- El efectivo siempre exige un turno abierto. Una transferencia de un pedido puede registrarse sin turno.
- **[P]** El dueño define el descuento máximo de los cajeros; inicia en 0 %.
- **Anular** revierte una venta completa mientras su turno siga abierto. Después, o si solo es una parte, se registra una **devolución**. Las ventas sin turno se corrigen con una devolución.
- Quien devuelve decide si el producto vuelve al stock o se registra como daño. Si se devuelve efectivo, sale del turno abierto de quien atiende.
- Repetir un envío por doble clic o mala conexión no duplica ventas ni pedidos: cada uno lleva una clave única.

## 10. Dinero y datos para facturar

- Dinero en `decimal(18,2)`, nunca `double`. Precios en pesos enteros, con el impuesto incluido.
- El total de cada línea se redondea al peso. **[P]** La parte que se paga en efectivo se redondea a los $50 más cercanos y la diferencia queda registrada.
- Impuesto por producto: excluido, exento, IVA 5 %, IVA 19 % o impuesto al consumo 8 %. Si el negocio no es responsable de IVA, no se discrimina IVA.
- Cada línea vendida guarda nombre, precio, costo, descuento, tarifa, base e impuesto. Cambiar el producto no altera ventas pasadas.

| Quién | Datos |
|---|---|
| Negocio | Tipo de persona, documento y dígito de verificación, razón social, nombre comercial, responsabilidad tributaria, dirección, municipio, correo y teléfono |
| Cliente | Consumidor final por defecto; si lo pide, los mismos datos tributarios |
| Venta | Consecutivo por negocio, fecha y hora, medio de pago, líneas, base, impuestos y total |

El dueño puede exportar sus ventas en CSV. Los códigos oficiales (documentos, municipios, unidades y medios de pago) se cargan desde catálogos y deben verificarse contra la documentación vigente de la DIAN al construirlos.

Todo comprobante dice: **"Comprobante de venta. No es una factura electrónica."** El registro explica que cada negocio debe confirmar sus obligaciones con un contador.

## 11. Seguridad, privacidad e identidad

- CSRF validado en todos los formularios y llamadas que cambian datos; borrar y cerrar sesión, solo con POST.
- Los formularios reciben modelos propios, no las entidades de la base, para que nadie cambie campos ocultos.
- Límite de intentos en ingreso, registro, recuperación y creación de pedidos; máximo 50 líneas por carrito.
- Imágenes: hasta 5 MB, JPG, PNG o WebP; se abren y se vuelven a guardar como WebP con un nombre generado.
- HTTPS, cookies seguras, cabeceras de seguridad y errores sin detalles internos.
- Registro de acciones sensibles: equipo, precios, ajustes, anulaciones y cierres.
- **Datos personales (Ley 1581 de 2012):** pedir solo lo necesario, guardar cuándo se autorizó y permitir consultar o corregir. Si se pide borrar, los datos se anonimizan salvo los que deban conservarse por ley. La política debe revisarla una persona experta antes de recibir negocios reales.
- **Identidad:** colores, fuentes y reglas del estándar, un solo botón principal por pantalla y estados con texto o ícono. Cada negocio cambia solo su logo y acento. Se usa en celular; la caja, además, en computador.
- Accesibilidad: contraste AA, uso con teclado y etiquetas en los campos.
- Las imágenes actuales de videojuegos se reemplazan por propias o con licencia libre.

## 12. Errores y pruebas

Los mensajes dicen qué pasó y qué hacer. Ventas, pedidos, devoluciones y cierres se guardan completos o no se guardan.

Pruebas con xUnit contra SQL Server real en contenedor, ejecutadas en GitHub Actions:

- Un negocio no puede leer, cambiar ni referenciar datos de otro, en todas las tablas propias.
- Dos compras simultáneas de la última unidad: solo una se completa.
- La suma de movimientos coincide con las existencias.
- Reservar, vencer, cancelar y pagar dejan el stock correcto.
- El cierre cuadra con pagos mixtos, cambio, retiros, devoluciones y redondeo.
- Enviar dos veces la misma venta crea una sola.
- Cálculo de impuestos, descuentos y costo promedio.
- Cada rol accede solo a lo permitido.
- Recorrido en navegador: pedir en la tienda y vender en la caja.

## 13. Panel y demostración

Panel del dueño: ventas por día, ganancia bruta, ticket promedio, medios de pago, más vendidos, por agotarse y por vencer. Las fechas se guardan en UTC y se muestran y agrupan en hora de Colombia. Las gráficas llevan ejes y unidades. La ganancia bruta es venta sin impuestos menos costo, y descuenta devoluciones.

`dotnet run -- cargar-demo` crea tres negocios inventados: ropa, tienda de barrio y tecnología, con nombres como "Laura Demo" y correos `@example.com`. **[P]** En la versión pública se puede entrar como dueño o cajero de demostración, y esos datos se reinician cada noche. Los negocios demo no pueden invitar personas ni enviar correos.

## 14. Publicación

- Configuración sensible fuera del código. El envío de correos usa un proveedor SMTP configurable; en desarrollo, los correos se guardan en una carpeta.
- Imágenes detrás de una interfaz: disco en desarrollo y almacenamiento de objetos en producción.
- Copias diarias y una restauración probada antes de recibir negocios reales.
- El alojamiento se elige en la etapa 5 comparando precios vigentes; debe ofrecer SQL Server, HTTPS y copias.
- Al final, Nicolas cambia el nombre del repositorio a `tienda-virtual` y agrega descripción, temas y enlace al portafolio.

## 15. Etapas

Cada etapa tiene su propio plan y termina funcionando y probada.

| Etapa | Resultado |
|---|---|
| 1. Base segura | .NET 10, cuentas, registro de negocios, aislamiento, roles, identidad visual, LICENSE, README inicial y pruebas automáticas |
| 2. Inventario | Catálogo adaptable, fotos, proveedores, movimientos, lotes y seriales |
| 3. Caja | Turnos, ventas, pagos, comprobantes, anulaciones y devoluciones |
| 4. Tienda | Compra rápida, reservas, pedidos y seguimiento |
| 5. Panel y publicación | Reportes, CSV, demo, capturas, README final y despliegue |

Desde la etapa 1 hasta la 4, la tienda pública muestra productos pero no permite finalizar compras: el proceso actual pierde las ventas y no debe seguir activo.

**Lo escribe Nicolas:** "Decisiones y aprendizajes" del README, con sus palabras.

**Queda a criterio de quien construya:** nombres internos, división de clases, librerías de gráficas e imágenes con licencia compatible, y detalle visual dentro del estándar.

## Cambios al construirlo

- **Estilos propios en lugar de Bootstrap.** La maqueta aprobada ya tenía su CSS; mantener las dos cosas sumaba peso sin aportar.
- **Una foto por producto**, no varias. Basta para elegir rápido; se puede ampliar.
- **Imágenes en disco.** Quedan detrás de `IImagenes` para cambiarlas por almacenamiento externo al publicar.
- **Fondo claro u oscuro** a elección de cada negocio, solo en su tienda.
- **Fiado (ventas a crédito): no incluido.** Es una decisión pendiente.
