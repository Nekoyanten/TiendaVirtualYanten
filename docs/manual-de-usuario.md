# Manual de usuario

Tienda Virtual Yantén reúne en un solo lugar la tienda en línea, el inventario y la caja de un negocio pequeño. Este manual explica cómo usarla según el papel que tengas.

| Si eres… | Lee |
|---|---|
| Dueño de un negocio | [1](#1-primeros-pasos), [2](#2-dueño-configurar-la-tienda), [3](#3-dueño-apariencia-de-la-tienda), [4](#4-productos), [5](#5-inventario), [6](#6-caja), [7](#7-pedidos), [8](#8-ventas-y-devoluciones), [9](#9-reportes) y [10](#10-equipo) |
| Cajero | [6](#6-caja), [7](#7-pedidos) y [8](#8-ventas-y-devoluciones) |
| Bodega | [5](#5-inventario) y [7](#7-pedidos) |
| Cliente de una tienda | [11](#11-cliente-comprar-en-una-tienda) |
| Administrador de la plataforma | [12](#12-administrador-de-la-plataforma) |

> **Importante.** La plataforma entrega *comprobantes de venta*, no facturas electrónicas. No cobra en línea: el negocio recibe el dinero por su cuenta y lo registra aquí.

---

## 1. Primeros pasos

### Probar sin crear cuenta

En la página de inicio, en modo desarrollo, aparecen tres negocios inventados: **Tienda Laura** (barrio), **Hilo Demo** (ropa) y **Nodo Demo** (tecnología). Cada uno tiene botones para entrar como dueño, cajero o bodega sin contraseña. Así puedes ver qué cambia según el rol.

### Crear tu negocio

1. Pulsa **Crear mi tienda** y escribe tu nombre, correo y una contraseña de al menos 10 caracteres.
2. Confirma tu correo con el enlace que te llega.
3. Escribe el **nombre del negocio** y elige **qué vendes**. El enlace de tu tienda se propone solo a partir del nombre (por ejemplo, `/panaderia-don-luis`).
4. Llegas al panel. Allí te dice qué falta para publicar.

Lo que elijas en "qué vendes" solo activa funciones iniciales. Puedes cambiarlas después en Ajustes:

| Tipo | Se activa |
|---|---|
| Ropa o calzado | Variantes (talla, color) |
| Tienda de barrio | Códigos de barras, venta por peso, vencimientos |
| Tecnología | Códigos de barras, seriales, garantía |
| Otro | Nada adicional |

### Publicar la tienda

Para publicar necesitas **un producto activo, un medio de pago y una forma de entrega**. En **Ajustes** verás qué falta y el botón **Publicar tienda**. Puedes ocultarla cuando quieras con **Ocultar tienda**; los pedidos ya hechos siguen visibles para tus clientes.

---

## 2. Dueño: configurar la tienda

**Panel → Ajustes.** Se divide en cuatro bloques:

- **Tu tienda:** nombre, frase corta, horario y WhatsApp (10 dígitos, empieza por 3).
- **Qué necesitas:** enciende o apaga variantes, códigos de barras, venta por medida, vencimientos, seriales y garantía. No puedes apagar una función que usa algún producto; el sistema te dice cuáles.
- **Entrega y pago:** recoger en tienda, domicilio y su tarifa, pedido mínimo, medios de pago (efectivo, tarjeta con datáfono, transferencia y a dónde transferir), horas para confirmar un pedido antes de que venza (2 a 72) y el descuento máximo que puede dar un cajero.
- **Datos para comprobantes y contador:** tipo de persona, documento, razón social, responsabilidad de IVA, dirección, municipio, correo y teléfono.

Cada cambio queda en **Ajustes → Registro de cambios**, con quién lo hizo y cuándo.

---

## 3. Dueño: apariencia de la tienda

**Panel → Ajustes → Apariencia.** A la derecha hay una **vista previa** que cambia mientras eliges. Tus clientes ven los cambios solo cuando pulsas **Guardar apariencia**.

| Opción | Qué hace |
|---|---|
| **Fondo** | Oscuro, claro o **un color que tú elijas**. Con un color propio, el texto se vuelve claro u oscuro solo para que siempre se lea. |
| **Color de acento** | El color de botones, enlaces y la franja de anuncio. Elige uno de la lista o uno **propio**. |
| **Tipo de letra** | Clásica (títulos con serifa), moderna (títulos gruesos) o sencilla (la letra del teléfono). |
| **Esquinas** | Suaves, rectas o redondas, en botones, campos y fotos. |
| **Cómo mostrar los productos** | **Lista**, para comprar rápido, o **cuadrícula**, con fotos grandes, ideal para ropa. |
| **Logo** | Imagen cuadrada. Aparece junto al nombre. |
| **Portada** | Imagen horizontal arriba de la tienda. Se recorta en proporción 16:5. |
| **Anuncio** | Una frase en una franja superior, como "Domicilio gratis los viernes". Déjalo vacío para no mostrarla. |
| **Instagram y Facebook** | Solo el usuario (por ejemplo, `mitienda`). Aparecen como enlaces al pie de la tienda. |

**El sistema cuida que tu tienda se lea bien.** Debajo del color de acento verás su contraste con el fondo. Si un color propio se lee mal (contraste menor que 4,5 a 1, el mínimo recomendado por la norma de accesibilidad WCAG AA), aparece un aviso en rojo y no se guarda hasta que elijas otro tono. Los colores de la lista se ajustan solos a cualquier fondo.

Para empezar de nuevo, pulsa **Volver a la apariencia inicial**. Eso restablece colores, letra, esquinas y vista, pero conserva tu logo, portada, anuncio y redes.

Las imágenes deben ser JPG, PNG o WebP de hasta 5 MB. El sistema las convierte a WebP y les pone un nombre nuevo.

---

## 4. Productos

**Panel → Productos → Nuevo producto** (solo el dueño).

- **Nombre, descripción, categoría y foto.** Puedes crear la categoría ahí mismo.
- **Impuesto incluido en el precio:** excluido, exento, IVA 5 %, IVA 19 % o impuesto al consumo 8 %.
- **Variantes:** si las activaste, define hasta dos opciones (por ejemplo, talla y color) y una fila por combinación con su precio, código de barras, referencia y stock mínimo.
- **Venta por medida:** kilogramo, litro o metro, y cuánto suma cada toque (por ejemplo, 0,25 kg).
- **Vencimiento, seriales y garantía**, según lo que tengas activo. Un producto no puede usar vencimiento y seriales a la vez.
- **Mostrar y vender:** desmárcalo para ocultar el producto sin perder su historial. Un producto con ventas no se borra, se desactiva.

> Crear el producto no le da existencias. Para eso registra una entrada en Inventario.

---

## 5. Inventario

**Panel → Inventario** (dueño y bodega). La tabla muestra por producto lo que hay **en bodega**, lo **apartado** por pedidos web, lo **disponible** (bodega menos apartado), el costo promedio y un estado: *Agotado*, *Hay vencidos*, *Por vencer*, *Queda poco* o *Bien*.

**Registrar movimiento** → elige el producto y **qué pasó**:

| Opción | Cuándo usarla | Pide |
|---|---|---|
| Llegó mercancía | Compraste o recibiste producto | Cantidad, costo por unidad sin impuestos, proveedor opcional y vencimiento o seriales si aplica |
| Conté y sobra / Conté y falta | El conteo físico no coincide | Cantidad y motivo |
| Se dañó / Se perdió / Se venció | Salida que no es venta | Cantidad y motivo |

- Las existencias **solo cambian con movimientos**. Ninguno se edita ni se borra; un error se corrige con otro movimiento.
- El costo se recalcula como **promedio ponderado** con cada entrada.
- Con vencimientos, se vende primero lo que vence antes y **nunca** un lote vencido.
- Un ajuste que dejaría sin respaldo un pedido apartado se rechaza.

En **Proveedores** guardas nombre, documento y teléfono.

---

## 6. Caja

**Panel → Caja** (dueño y cajero).

### Abrir el turno

Cuenta el dinero que hay en la caja, escríbelo en **Base en efectivo** y pulsa **Abrir turno**. Cada persona tiene como máximo un turno abierto.

### Vender

1. **Escanea** el código de barras o escribe el nombre y presiona **Enter**. El lector funciona como un teclado.
2. Ajusta cantidades. Si el producto tiene seriales, elige cuál se entrega.
3. Elige el pago: **Efectivo**, **Todo con tarjeta**, **Todo por transferencia** o **Dividir el pago**. El cambio solo sale del efectivo, y el efectivo se redondea a los $50 más cercanos.
4. Si hace falta, abre **Descuento o datos del comprador**. El cajero no puede pasar el descuento máximo que fijó el dueño.
5. Pulsa **Cobrar**. Aparece el comprobante para **imprimir** (80 mm) o **enviar por WhatsApp**.

**Atajos de teclado:** `F2` va a la búsqueda, `F4` al efectivo, `Enter` en el efectivo cobra y `Esc` limpia la búsqueda. Puedes vender sin usar el ratón.

Un doble clic o una conexión lenta no duplican la venta: cada cobro lleva una clave única.

### Ingresos y retiros

Abajo de la caja: **Ingresar o retirar dinero**, con valor y motivo obligatorio.

### Cerrar el turno

**Cerrar turno** → cuenta todo el efectivo, incluida la base, y escríbelo **antes** de ver cuánto se esperaba. Luego el sistema muestra la diferencia; si no cuadra, pide un motivo.

`Esperado = base + ventas en efectivo + ingresos − retiros − devoluciones en efectivo`

El dueño ve todos los turnos en **Ver turnos**. Un turno cerrado no se modifica.

---

## 7. Pedidos

**Panel → Pedidos** (todos los roles). Los pedidos llegan de la tienda en línea.

Estados: `Nuevo → Confirmado → Listo o En camino → Entregado`. Desde cualquiera de ellos puede pasar a `Cancelado`. El pago es aparte: *Pendiente* o *Pagado*.

- Al crearse, el pedido **aparta** el stock. Si nadie lo confirma en el plazo que fijaste, vence y lo libera.
- **Registrar pago** crea la venta y convierte lo apartado en salida.
- Un pedido contra entrega puede salir sin pagar, pero solo pasa a *Entregado* cuando se registra el pago.
- **Cancelar** sin pagar libera lo apartado y el cliente ve el motivo. Si ya se pagó, se registra una devolución de su venta.
- Si el producto tiene seriales, se eligen al preparar.

---

## 8. Ventas y devoluciones

**Panel → Ventas** (dueño y cajero). Abre una venta para ver su detalle, imprimirla o reenviarla.

- **Anular toda la venta:** solo mientras su turno siga abierto. Devuelve el stock y el dinero.
- **Registrar una devolución:** por partes y en cualquier momento. Eliges cantidad, si el producto vuelve al inventario o está dañado, en qué medio se devuelve el dinero y el motivo. Nunca se devuelve más de lo pagado.

El cajero solo puede anular o devolver ventas de su turno abierto. Una venta nunca se edita: guarda el precio, costo e impuesto del momento.

---

## 9. Reportes

**Panel → Inicio** (solo el dueño):

- Vendido, número de ventas, **ganancia bruta** (venta sin impuestos menos costo) y margen.
- Gráfica de **ventas por día**, en hora de Colombia.
- Más vendidos, por agotarse, por vencer en 15 días y cómo pagaron.
- **Descargar CSV** entre dos fechas, con el detalle de impuestos para tu contador.

---

## 10. Equipo

**Panel → Ajustes → Equipo** (solo el dueño). Invita por correo y elige el rol:

| Acción | Dueño | Cajero | Bodega |
|---|:-:|:-:|:-:|
| Ajustes, apariencia, equipo, costos y reportes | Sí | – | – |
| Vender, cobrar y manejar su turno | Sí | Sí | – |
| Anular o devolver | Sí | Solo su turno abierto | – |
| Atender pedidos | Sí | Sí | Preparar |
| Crear y editar productos y precios | Sí | – | – |
| Entradas y ajustes de inventario | Sí | – | Sí |

La invitación vence en 7 días y sirve una sola vez. Un negocio siempre conserva al menos un dueño. Quitar a alguien tiene efecto en su siguiente acción.

---

## 11. Cliente: comprar en una tienda

1. Abre el enlace de la tienda, por ejemplo `/tienda-laura`.
2. **Busca** o filtra por categoría. Agrega con **Agregar** o con los botones **−** y **+** sin salir de la lista. Si hay tallas, toca la que quieras.
3. Pulsa **Pedir** en la barra inferior.
4. Escribe tu nombre, celular, forma de entrega (y dirección si es domicilio), medio de pago y autoriza el uso de tus datos. El correo es opcional.
5. Recibes un enlace de seguimiento con el estado del pedido y un botón para escribir por WhatsApp al negocio.

No necesitas cuenta. Si tienes una, en **Mis pedidos** ves tu historial y puedes **repetir tu último pedido** con los precios actuales. Si un precio cambió o no alcanza el stock, se te muestra antes de confirmar.

---

## 12. Administrador de la plataforma

Ve la lista de negocios y puede **suspenderlos o reactivarlos**. No ve sus ventas ni sus clientes. Un negocio suspendido no recibe pedidos y su panel queda en solo consulta. El primer administrador se crea por consola; ver el [README](../README.md#crear-el-administrador-de-la-plataforma).

---

## Preguntas frecuentes

**No puedo publicar la tienda.** Revisa en Ajustes la línea "Falta": necesitas un producto activo, un medio de pago y una forma de entrega.

**No me deja guardar un color.** El acento propio se lee mal sobre tu fondo. Prueba un tono más oscuro sobre fondo claro, o más claro sobre fondo oscuro, hasta que el aviso se ponga en verde.

**El producto aparece agotado aunque lo creé.** Crear un producto no le da existencias: registra una entrada en Inventario.

**Un pedido desapareció de "apartado".** Venció porque nadie lo confirmó a tiempo. Puedes ampliar el plazo en Ajustes → Horas para confirmar un pedido.

**No puedo apagar una función.** Algún producto la usa. El mensaje dice cuáles; cámbialos o desactívalos primero.

**La caja no cuadra.** Revisa en el turno los ingresos, retiros y devoluciones en efectivo. Si la diferencia es real, escribe el motivo al cerrar; queda registrado.
