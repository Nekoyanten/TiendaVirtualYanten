# Plan de pruebas

Cómo se comprueba que el sistema hace lo que promete. Hay dos niveles: **pruebas automáticas**, que corren en cada cambio, y **pruebas manuales**, para lo que se juzga mirando la pantalla.

## 1. Cómo ejecutarlas

```
dotnet test tests/TiendaVirtualYanten.Tests
```

- Crean una base de datos SQL Server temporal en LocalDB y la borran al terminar. No tocan tu base de desarrollo.
- Para otro servidor, define la variable `PRUEBAS_CONEXION` sin el nombre de la base.
- En GitHub corren solas en cada `push` y pull request, contra SQL Server 2022 en un contenedor (`.github/workflows`).

**Estado al 25 de diciembre de 2026:** 88 pruebas, 88 correctas, unos 12 segundos.

> Si la aplicación está abierta mientras pruebas, Windows bloquea `bin\Debug`. Ciérrala o usa `dotnet test tests/TiendaVirtualYanten.Tests -c Release`.

## 2. Qué cubren

Las pruebas usan **SQL Server real**, no una base en memoria: la separación entre negocios, las actualizaciones condicionales de stock y la concurrencia dependen del motor real.

| Archivo | Nivel | Qué verifica |
|---|---|---|
| `CalculoTests.cs` | Unitario | Impuestos, redondeo a $50, dígito de verificación del NIT, pagos mixtos, CSV seguro, BCrypt y enlaces reservados |
| `AparienciaTests.cs` | Unitario | Fórmula de contraste WCAG, paletas legibles con cualquier fondo, rechazo de colores ilegibles o inválidos y versión de la hoja de estilos |
| `NegocioTests.cs` | Integración con base real | Separación entre negocios, inventario, concurrencia, caja, devoluciones y pedidos |
| `WebTests.cs` | Aplicación completa por HTTP | Permisos por rol, CSRF, límite de intentos, compra sin cuenta, suspensión y apariencia de punta a punta |

### 2.1 Separación entre negocios (lo más importante)

| Prueba | Comprueba |
|---|---|
| `Un_negocio_no_ve_ni_vende_lo_de_otro` | Un negocio no lee ni vende productos de otro |
| `La_base_rechaza_relaciones_entre_negocios` | La propia base impide enlazar datos de dos negocios |
| `Sin_negocio_no_hay_datos` | Sin negocio actual, las consultas no devuelven nada |
| `El_panel_ajeno_no_existe_y_sin_sesion_pide_entrar` | El panel de otro negocio responde 404; sin sesión pide entrar |

### 2.2 Inventario

| Prueba | Comprueba |
|---|---|
| `El_costo_es_promedio_ponderado` | El costo se recalcula con cada entrada |
| `Sale_primero_lo_que_vence_primero_y_nunca_lo_vencido` | Orden por vencimiento y bloqueo de lotes vencidos |
| `Un_ajuste_no_deja_existencias_negativas_ni_toca_reservas` | Los ajustes respetan existencias y apartados |
| `Cada_serial_se_vende_una_vez` | Un serial no se vende dos veces |
| `Diez_ventas_a_la_vez_de_la_ultima_unidad_dejan_una` | **Concurrencia:** diez compras simultáneas de la última unidad, solo una se completa |
| `Mostrador_y_web_compiten_por_el_mismo_inventario` | Caja y tienda en línea descuentan del mismo stock |

En todas, la suma de movimientos debe coincidir con las existencias (`CuadraAsync`).

### 2.3 Caja y ventas

| Prueba | Comprueba |
|---|---|
| `Repetir_el_envio_no_duplica_la_venta` | Doble envío, una venta |
| `Guarda_precio_costo_e_impuesto_del_momento` | La venta no cambia si después cambia el producto |
| `El_cajero_no_pasa_su_descuento_maximo_ni_vende_sin_turno` | Límites del cajero |
| `Anular_devuelve_lotes_y_dinero` | La anulación revierte todo |
| `Devolver_por_partes_no_entrega_mas_de_lo_pagado` | Tope de devoluciones |
| `Dos_devoluciones_a_la_vez_dejan_una` | Concurrencia en devoluciones |
| `El_cierre_exige_motivo_si_no_cuadra` | Cierre de turno |
| `El_impuesto_sale_del_precio` | Base e impuesto desde el precio con impuesto incluido |
| `El_efectivo_va_a_los_50_mas_cercanos` | Redondeo del efectivo |
| `Pago_mixto_da_cambio_solo_del_efectivo` | El cambio sale solo del efectivo |
| `No_se_cobra_de_mas_con_tarjeta` | La tarjeta no supera el total |

### 2.4 Pedidos

| Prueba | Comprueba |
|---|---|
| `Reserva_cobra_y_entrega` | Ciclo completo: apartar, cobrar y entregar |
| `Vencido_o_cancelado_libera_una_sola_vez` | El stock apartado se libera una sola vez |
| `Avisa_si_cambio_el_precio_y_no_deja_reservas` | Cambio de precio entre ver y pedir |
| `Doble_envio_crea_un_pedido` | Doble envío, un pedido |
| `Un_cliente_compra_sin_cuenta` | Compra completa por HTTP, sin cuenta, con texto peligroso en el nombre |

### 2.5 Apariencia

| Prueba | Comprueba |
|---|---|
| `El_contraste_sigue_la_formula_WCAG` | 21 para negro y blanco, 1 para colores iguales, 4,54 para el gris `#767676` |
| `Los_acentos_de_la_lista_se_leen_en_ambos_fondos` | Los 6 acentos × 2 fondos cumplen 4,5 a 1 |
| `Con_un_fondo_propio_todo_el_texto_se_lee` | 12 fondos difíciles (negro, blanco, grises medios, colores saturados) × 6 acentos: texto, secundario, acento, estados, barra superior y bordes cumplen contraste |
| `El_tema_se_deduce_del_fondo_propio` | Un fondo crema da tema claro; uno azul noche, oscuro |
| `Un_acento_propio_ilegible_se_rechaza_con_un_mensaje_claro` | Amarillo sobre claro se rechaza con el contraste y una sugerencia |
| `Los_valores_que_no_son_colores_se_rechazan` | Texto, colores incompletos o `javascript:` no llegan a la hoja de estilos |
| `La_version_de_la_hoja_cambia_solo_si_cambian_los_colores` | Caché correcta |
| `El_dueno_cambia_la_apariencia_y_la_tienda_la_muestra` | De punta a punta: guardar, ver la tienda, descargar `estilo.css`, anuncio escapado y registro en auditoría |
| `Un_acento_ilegible_no_se_guarda` | El formulario rechaza y la vista previa avisa |
| `La_hoja_de_estilo_se_sirve_aunque_la_tienda_este_cerrada` | La página "tienda cerrada" conserva sus colores |

### 2.6 Seguridad y permisos

| Prueba | Comprueba |
|---|---|
| `Cada_rol_ve_solo_lo_suyo` | Matriz de 3 roles × páginas del panel (200 o 403) |
| `No_se_queda_sin_duenos` | El último dueño no se puede quitar |
| `Sin_token_CSRF_no_se_cambia_nada` | Formularios y JSON sin token se rechazan |
| `Frena_muchos_intentos_y_no_muestra_detalles` | Límite de intentos (429) y cabecera CSP |
| `En_produccion_no_hay_entrada_de_demostracion` | La entrada sin contraseña no existe en producción |
| `La_clave_usa_BCrypt` | Contraseñas con BCrypt |
| `El_CSV_no_ejecuta_formulas` | Sin inyección de fórmulas en el CSV |
| `Enlaces_no_permitidos` | Palabras reservadas y formato del enlace |

## 3. Pruebas manuales

Hazlas con los datos de demostración (`dotnet run --launch-profile http`, luego http://localhost:5027). Para empezar de cero: `dotnet run --launch-profile http -- cargar-demo`.

Marca cada caso como ✓ o ✕ y anota lo que viste si falla.

### Apariencia

| # | Pasos | Resultado esperado |
|---|---|---|
| M-01 | Entra como dueño de Hilo Demo → Ajustes → Apariencia | La vista previa muestra fondo crema, acento lavanda, esquinas redondas y productos en cuadrícula |
| M-02 | Elige "Un color que yo elija" y prueba un fondo negro, uno blanco y un gris medio | El texto de la vista previa cambia entre claro y oscuro y siempre se lee |
| M-03 | Acento propio amarillo `#ffff00` con fondo claro | Aviso rojo con el contraste; al guardar, error y no se guarda |
| M-04 | Cambia letra, esquinas y vista | La vista previa cambia al instante, sin recargar |
| M-05 | Escribe un anuncio y guarda; abre la tienda | La franja aparece arriba con el texto |
| M-06 | Sube una portada horizontal (en un negocio propio, no demo) | Aparece arriba de la tienda, recortada sin deformarse |
| M-07 | Escribe `@mitienda` en Instagram y guarda | Al pie de la tienda hay un enlace a instagram.com/mitienda |
| M-08 | Pulsa "Volver a la apariencia inicial" | Vuelven fondo oscuro y acento turquesa; logo, portada y anuncio se conservan |
| M-09 | Abre la tienda en un celular o con la ventana angosta | La cuadrícula pasa a una o dos columnas y nada se corta |
| M-10 | Entra como cajero y abre `/hilo-demo/panel/ajustes/apariencia` | Error 403 |

### Tienda y pedidos

| # | Pasos | Resultado esperado |
|---|---|---|
| M-11 | En Tienda Laura, agrega tres productos y pide sin cuenta | Tres pantallas, menos de un minuto; llega al seguimiento |
| M-12 | Entra como dueño → Pedidos → confirma, registra pago y entrega | La venta aparece en Ventas y el stock baja |
| M-13 | Pide y no confirmes; espera el plazo (o bájalo a 2 horas) | El pedido vence y el stock apartado vuelve |

### Caja

| # | Pasos | Resultado esperado |
|---|---|---|
| M-14 | Como cajero, abre turno con $100.000 | El turno queda abierto |
| M-15 | Vende tres productos usando solo el teclado: escribe y `Enter`, `F4`, monto, `Enter` | Venta registrada sin tocar el ratón; aparece el comprobante |
| M-16 | Paga $10.000 en tarjeta y el resto en efectivo | El cambio se calcula solo sobre el efectivo |
| M-17 | Imprime el comprobante | Sale en formato de 80 mm con "No es una factura electrónica" |
| M-18 | Cierra el turno contando $1.000 menos | Muestra la diferencia y exige motivo |

### Inventario y reportes

| # | Pasos | Resultado esperado |
|---|---|---|
| M-19 | Como bodega, registra una entrada de 10 unidades a otro costo | Sube el stock y cambia el costo promedio |
| M-20 | Registra "Se dañó" sin motivo | Se pide el motivo |
| M-21 | Como dueño, descarga el CSV del mes y ábrelo en Excel | Columnas con base e impuestos; ninguna celda se ejecuta como fórmula |

### Accesibilidad

| # | Pasos | Resultado esperado |
|---|---|---|
| M-22 | Recorre la tienda y la caja solo con `Tab`, `Enter` y espacio | Todo se alcanza y el foco se ve |
| M-23 | Revisa con un lector de pantalla (NVDA o Narrador) un producto y el carrito | Lee nombre, precio y cantidad |

## 4. Criterios para aceptar un cambio

1. `dotnet build` sin errores ni advertencias.
2. `dotnet test` con todas las pruebas correctas.
3. Las pruebas manuales del área tocada, en verde.
4. Si cambia el modelo de datos, una migración nueva en `Data/Migrations` que conserve los datos existentes.
5. Si cambia lo que ve el usuario, el [manual](manual-de-usuario.md) actualizado.

## 5. Lo que aún no se prueba

- Recorrido automático en navegador (pedir en la tienda y vender en la caja). Está en el diseño y hoy se cubre con M-11 y M-15.
- Envío real de correos: en desarrollo se guardan en la carpeta `correos/`.
- Carga con muchos negocios a la vez.
