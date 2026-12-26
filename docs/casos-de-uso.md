# Casos de uso

Describe qué hace cada actor con el sistema, qué debe pasar y qué pasa cuando algo sale mal. Cada caso indica las pruebas automáticas que lo verifican (ver [plan de pruebas](plan-de-pruebas.md)).

## Actores

| Actor | Descripción |
|---|---|
| **Dueño** | Crea y configura el negocio. Puede hacer todo dentro de él. |
| **Cajero** | Vende en el mostrador y atiende pedidos. |
| **Bodega** | Registra entradas y ajustes de inventario y prepara pedidos. |
| **Cliente** | Compra en la tienda en línea, con o sin cuenta. |
| **Administrador** | Suspende o reactiva negocios. No ve sus datos. |
| **Sistema** | Tareas programadas: vence pedidos no confirmados. |

## Resumen

| Código | Caso | Actor principal |
|---|---|---|
| CU-01 | Crear cuenta y negocio | Dueño |
| CU-02 | Configurar y publicar la tienda | Dueño |
| CU-03 | Personalizar la apariencia | Dueño |
| CU-04 | Crear un producto | Dueño |
| CU-05 | Registrar un movimiento de inventario | Bodega, Dueño |
| CU-06 | Abrir y cerrar un turno de caja | Cajero, Dueño |
| CU-07 | Vender en el mostrador | Cajero, Dueño |
| CU-08 | Anular o devolver una venta | Cajero, Dueño |
| CU-09 | Comprar en la tienda en línea | Cliente |
| CU-10 | Atender un pedido | Cajero, Bodega, Dueño |
| CU-11 | Vencer pedidos no confirmados | Sistema |
| CU-12 | Invitar y administrar el equipo | Dueño |
| CU-13 | Consultar reportes y exportar ventas | Dueño |
| CU-14 | Suspender un negocio | Administrador |

```mermaid
flowchart LR
    D([Dueño]) --- CU01[CU-01 Crear negocio] & CU02[CU-02 Configurar y publicar] & CU03[CU-03 Apariencia] & CU04[CU-04 Producto] & CU12[CU-12 Equipo] & CU13[CU-13 Reportes]
    B([Bodega]) --- CU05[CU-05 Inventario] & CU10[CU-10 Atender pedido]
    C([Cajero]) --- CU06[CU-06 Turno] & CU07[CU-07 Vender] & CU08[CU-08 Anular o devolver] & CU10
    K([Cliente]) --- CU09[CU-09 Comprar en línea]
    S([Sistema]) --- CU11[CU-11 Vencer pedidos]
    A([Administrador]) --- CU14[CU-14 Suspender negocio]
    CU09 -.aparta stock.-> CU10
    CU07 -.descuenta.-> CU05
```

---

### CU-01 Crear cuenta y negocio

**Actor:** dueño. **Precondición:** ninguna.

**Flujo principal**
1. La persona se registra con nombre, correo y contraseña de 10 caracteres o más.
2. El sistema envía un enlace de confirmación.
3. La persona confirma y entra.
4. Escribe el nombre del negocio y su enlace, y elige qué vende.
5. El sistema crea el negocio, la hace dueña y activa las funciones del tipo.

**Flujos alternos**
- 1a. El correo ya existe → mensaje y no se crea otra cuenta.
- 4a. El enlace está ocupado o es una palabra reservada (`registro`, `cuenta`, `plataforma`…) → se pide otro.
- 3a. Cinco contraseñas erradas seguidas → la cuenta se bloquea 10 minutos.

**Postcondición:** existe un negocio sin publicar con una persona dueña.
**Pruebas:** `Enlaces_no_permitidos`, `La_clave_usa_BCrypt`, `Frena_muchos_intentos_y_no_muestra_detalles`.

### CU-02 Configurar y publicar la tienda

**Actor:** dueño. **Precondición:** tiene un negocio.

**Flujo principal**
1. Entra a Ajustes y completa contacto, entrega, pagos y datos tributarios.
2. Guarda. El sistema registra el cambio en la auditoría.
3. Pulsa **Publicar tienda**. La tienda queda visible en su enlace.

**Flujos alternos**
- 3a. Falta un producto activo, un medio de pago o una forma de entrega → el botón está deshabilitado y se lista lo que falta.
- 1a. Intenta apagar una función que usa algún producto → se rechaza y se nombran los productos.
- 1b. Activa transferencia sin decir a dónde → error en ese campo.

**Pruebas:** `Cada_rol_ve_solo_lo_suyo` (solo el dueño entra a Ajustes).

### CU-03 Personalizar la apariencia

**Actor:** dueño. **Precondición:** tiene un negocio.

**Flujo principal**
1. Entra a Ajustes → Apariencia.
2. Elige fondo (oscuro, claro o un color propio), color de acento (de la lista o propio), tipo de letra, esquinas y vista de productos.
3. La vista previa se actualiza mientras elige, con los mismos colores que calculará la tienda.
4. Opcionalmente sube logo y portada, escribe un anuncio y sus redes.
5. Guarda. El sistema calcula la paleta completa, la guarda y la tienda la muestra de inmediato.

**Flujos alternos**
- 2a. El acento propio contrasta menos de 4,5 a 1 con el fondo → la vista previa avisa en rojo; al guardar se rechaza con el contraste obtenido y una sugerencia ("prueba un tono más oscuro").
- 2b. Llega un valor que no es un color (por ejemplo, manipulando el formulario) → se rechaza; la hoja de estilos nunca contiene otra cosa que colores válidos.
- 4a. La imagen no es JPG, PNG o WebP, o pesa más de 5 MB → se rechaza.
- 4b. Es un negocio de demostración → no se permiten imágenes.
- 6. Pulsa **Volver a la apariencia inicial** → se restablecen colores, letra, esquinas y vista; se conservan imágenes, anuncio y redes.

**Reglas**
- Con un fondo propio, el texto, los textos secundarios, los colores de estado y la barra superior se derivan solos y siempre cumplen contraste AA.
- La hoja de estilos de cada tienda (`/{negocio}/estilo.css`) lleva una versión en la dirección, así el navegador la guarda en caché y pide la nueva solo cuando cambia.
- Solo el dueño puede cambiar la apariencia.

**Pruebas:** toda la clase `AparienciaTests`, `El_dueno_cambia_la_apariencia_y_la_tienda_la_muestra`, `Un_acento_ilegible_no_se_guarda`, `La_hoja_de_estilo_se_sirve_aunque_la_tienda_este_cerrada`, `Cada_rol_ve_solo_lo_suyo`.

### CU-04 Crear un producto

**Actor:** dueño.

**Flujo principal:** escribe nombre, categoría, impuesto y precio; según las funciones activas, define variantes, medida, vencimiento, seriales o garantía; sube una foto y guarda.

**Flujos alternos**
- El código de barras ya existe en el negocio → se rechaza.
- Marca vencimiento y seriales a la vez → se rechaza.
- Quiere borrar un producto con historial → solo puede desactivarlo.

**Pruebas:** `Guarda_precio_costo_e_impuesto_del_momento`.

### CU-05 Registrar un movimiento de inventario

**Actor:** bodega o dueño.

**Flujo principal**
1. Elige producto y tipo: entrada, sobrante, faltante, daño, pérdida o vencimiento.
2. Escribe la cantidad y, según el caso, costo, proveedor, vencimiento, lote, seriales o motivo.
3. El sistema crea el movimiento, actualiza existencias y, en entradas, el costo promedio ponderado.

**Flujos alternos**
- La salida dejaría existencias negativas o tocaría lo apartado por pedidos → se rechaza y se muestran los pedidos a resolver.
- Falta el motivo en un ajuste → se pide.
- Un serial ya existe para ese producto → se rechaza.

**Postcondición:** la suma de movimientos coincide con las existencias.
**Pruebas:** `El_costo_es_promedio_ponderado`, `Un_ajuste_no_deja_existencias_negativas_ni_toca_reservas`, `Cada_serial_se_vende_una_vez`, `Sale_primero_lo_que_vence_primero_y_nunca_lo_vencido`.

### CU-06 Abrir y cerrar un turno de caja

**Actor:** cajero o dueño.

**Flujo principal**
1. Abre el turno con la base en efectivo.
2. Durante el turno vende y registra ingresos o retiros con motivo.
3. Al cerrar, cuenta el efectivo **sin ver** lo esperado.
4. El sistema calcula `base + ventas en efectivo + ingresos − retiros − devoluciones en efectivo` y muestra la diferencia.

**Flujos alternos**
- 1a. Ya tiene un turno abierto en ese negocio → se rechaza.
- 4a. Hay diferencia → se exige un motivo para cerrar.

**Pruebas:** `El_cierre_exige_motivo_si_no_cuadra`, `Pago_mixto_da_cambio_solo_del_efectivo`.

### CU-07 Vender en el mostrador

**Actor:** cajero o dueño. **Precondición:** turno abierto si hay efectivo.

**Flujo principal**
1. Escanea o busca productos y ajusta cantidades.
2. Elige uno o varios medios de pago.
3. El sistema calcula impuestos, redondea el efectivo a $50 y calcula el cambio.
4. Cobra. Se descuenta el stock, se guarda la venta con su consecutivo y se muestra el comprobante.

**Flujos alternos**
- 1a. No alcanza el stock (otra persona vendió la última unidad a la vez) → se informa cuánto queda y no se guarda nada.
- 2a. El pago con tarjeta supera el total → se rechaza.
- 2b. El cajero pasa su descuento máximo → se rechaza.
- 4a. Se envía dos veces el mismo cobro → se guarda una sola venta.

**Pruebas:** `Diez_ventas_a_la_vez_de_la_ultima_unidad_dejan_una`, `Repetir_el_envio_no_duplica_la_venta`, `No_se_cobra_de_mas_con_tarjeta`, `El_cajero_no_pasa_su_descuento_maximo_ni_vende_sin_turno`, `El_impuesto_sale_del_precio`, `El_efectivo_va_a_los_50_mas_cercanos`.

### CU-08 Anular o devolver una venta

**Actor:** cajero (solo su turno abierto) o dueño.

**Flujo principal (anular):** con el turno de la venta abierto, se anula completa con motivo; vuelven el stock, los lotes y el dinero.
**Flujo principal (devolver):** elige cantidades, si el producto vuelve al inventario o se registra como daño, el medio de devolución y el motivo.

**Flujos alternos**
- El turno ya cerró → no se puede anular, solo devolver.
- Se intenta devolver más de lo pagado → se rechaza.
- Dos devoluciones simultáneas de la misma unidad → queda una.

**Pruebas:** `Anular_devuelve_lotes_y_dinero`, `Devolver_por_partes_no_entrega_mas_de_lo_pagado`, `Dos_devoluciones_a_la_vez_dejan_una`.

### CU-09 Comprar en la tienda en línea

**Actor:** cliente. **Precondición:** la tienda está publicada y no suspendida.

**Flujo principal**
1. Busca, filtra y agrega productos sin salir de la lista.
2. Pulsa **Pedir** y escribe nombre, celular, entrega, medio de pago y autorización de datos.
3. El sistema verifica precios y stock en el servidor, aparta el stock y crea el pedido con un código imposible de adivinar.
4. El cliente ve el seguimiento.

**Flujos alternos**
- 3a. Un precio cambió desde que lo vio → se muestra el cambio y se pide confirmar de nuevo; no se aparta nada.
- 3b. No alcanza el stock → se indica cuánto queda.
- 3c. Doble envío → un solo pedido.
- 1a. La tienda está cerrada o suspendida → se muestra que no está abierta.
- 1b. Tiene cuenta → puede repetir su último pedido con los precios actuales.

**Pruebas:** `Un_cliente_compra_sin_cuenta`, `Avisa_si_cambio_el_precio_y_no_deja_reservas`, `Doble_envio_crea_un_pedido`, `Mostrador_y_web_compiten_por_el_mismo_inventario`, `Suspendido_cierra_la_tienda_y_deja_el_panel_en_consulta`.

### CU-10 Atender un pedido

**Actor:** cajero o dueño; bodega solo prepara.

**Flujo principal:** confirma, marca listo o en camino, registra el pago (se crea la venta y lo apartado pasa a salida) y lo entrega.

**Flujos alternos**
- Contra entrega: puede salir sin pagar, pero no pasa a *Entregado* sin el pago.
- Cancelar sin pago → libera lo apartado una sola vez. Con pago → exige devolución.

**Pruebas:** `Reserva_cobra_y_entrega`, `Vencido_o_cancelado_libera_una_sola_vez`.

### CU-11 Vencer pedidos no confirmados

**Actor:** sistema. Cada 5 minutos busca pedidos *Nuevo* más antiguos que el plazo del negocio (2 a 72 horas), los cancela y libera su stock una sola vez.
**Pruebas:** `Vencido_o_cancelado_libera_una_sola_vez`.

### CU-12 Invitar y administrar el equipo

**Actor:** dueño. Invita por correo con un rol; la invitación vence en 7 días y se usa una vez. Puede cambiar roles o quitar personas.
**Flujo alterno:** quitar o degradar al último dueño → se rechaza.
**Pruebas:** `No_se_queda_sin_duenos`, `Cada_rol_ve_solo_lo_suyo`.

### CU-13 Consultar reportes y exportar ventas

**Actor:** dueño. Ve ventas, ganancia bruta, margen, gráfica por día, más vendidos, por agotarse y por vencer. Descarga un CSV con impuestos.
**Regla:** el CSV neutraliza celdas que empiezan por `=`, `+`, `-` o `@` para que una hoja de cálculo no las ejecute como fórmulas.
**Pruebas:** `El_CSV_no_ejecuta_formulas`.

### CU-14 Suspender un negocio

**Actor:** administrador. Suspende o reactiva un negocio. Suspendido, no recibe pedidos y su panel queda en consulta.
**Pruebas:** `Suspendido_cierra_la_tienda_y_deja_el_panel_en_consulta`.

---

## Reglas transversales

| Regla | Cómo se cumple | Pruebas |
|---|---|---|
| Un negocio nunca ve ni cambia datos de otro | Filtro global por negocio y claves foráneas que incluyen el negocio | `Un_negocio_no_ve_ni_vende_lo_de_otro`, `La_base_rechaza_relaciones_entre_negocios`, `Sin_negocio_no_hay_datos`, `El_panel_ajeno_no_existe_y_sin_sesion_pide_entrar` |
| Nada cambia sin token CSRF | Validación automática en todo POST | `Sin_token_CSRF_no_se_cambia_nada` |
| Los errores no muestran detalles internos | Página de error genérica en producción | `Frena_muchos_intentos_y_no_muestra_detalles` |
| La demostración no existe en producción | La entrada sin contraseña solo se registra en desarrollo | `En_produccion_no_hay_entrada_de_demostracion` |
