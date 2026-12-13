# Casos de prueba funcionales de compra de accesorios para impresión 3D

La numeración de flujos corresponde al enunciado del caso de uso. Salvo en CAC-00, se parte de una sesión iniciada como `peter@uclm.es` y un carrito vacío. Los datos están en el [plan de pruebas](PlanPruebasCompraAccesorios.md). Datos de envío: Peter Jackson, Calle Mayor 12, Albacete, 600123456 y Bizum.

| ID | Origen | Pasos y datos | Resultado esperado |
|---|---|---|---|
| CAC-00 | Precondición | Sin iniciar sesión, abrir por URL la selección, la confirmación y el detalle `/comprasaccesorios/detalle/1`. | Se redirige a iniciar sesión y no se muestra el catálogo, el formulario ni los datos de la compra. |
| CAC-01 | Flujo básico | Abrir *Comprar accesorios* desde el menú. Comprobar el catálogo. Añadir 2 Espátulas y 1 Termistor, pulsar *Finalizar compra*, rellenar los datos válidos y pulsar *Confirmar y pagar*. | El catálogo muestra 7 accesorios con nombre, categoría, compatibilidad, cantidad disponible y precio (no aparece el Ventilador sin stock). El carrito muestra Espátula 2 × 5,90 € = **11,80 €**, Termistor 1 × 6,20 € = **6,20 €** y total **18,00 €**. La confirmación muestra nombre, categoría, compatibilidad, cantidad, precio por unidad y subtotal de cada línea, y el total **18,00 €**. Se abre el detalle de la compra nueva con nombre, apellidos, dirección de envío, teléfono, fecha de hoy, las dos líneas y el total **18,00 €**. |
| CAC-02 | FA 2.1 | Con la API controlada sin accesorios con stock, abrir la selección. | Se muestra *No existen accesorios disponibles con stock en este momento.*, no hay filas y *Finalizar compra* está deshabilitado. |
| CAC-03a | FA 2.2 | Filtrar por nombre `boquilla` y categoría *Todas*. | Boquilla de Acero Endurecido 0.6mm, Boquilla de Latón 0.4mm y Kit de Limpieza de Boquillas y Agujas. |
| CAC-03b | FA 2.2 | Nombre vacío y categoría *Herramientas*. | Alicate de Corte de Precisión y Espátula de Retirada de Piezas. |
| CAC-03c | FA 2.2 | Nombre `boquilla` y categoría *Boquillas*. | Solo las dos boquillas. |
| CAC-03d | FA 2.2 | Nombre `termistor` y categoría *Herramientas*. | Sin resultados y aviso *No hay accesorios que coincidan con la búsqueda.* |
| CAC-03e | FA 2.1 / 2.2 | Nombre `ventilador` y categoría *Repuestos* (accesorio con stock 0). | Sin resultados: los accesorios sin stock no se ofrecen. |
| CAC-04a | FA 3.1 (límite superior + 1) | Escribir 26 unidades del Alicate (stock 25) y pulsar *Añadir*. Después escribir 2 y pulsar *Añadir*. | Primero se muestra *Solo hay 25 unidades disponibles de Alicate de Corte de Precisión.* y el carrito sigue vacío. Tras corregir, el carrito tiene Alicate 2 × 8,75 € = **17,50 €**. |
| CAC-04b | FA 3.1 (límite inferior − 1) | Igual que CAC-04a con 0 unidades. | Se muestra *La cantidad debe ser al menos 1.* y tras corregir a 2 se añade con **17,50 €**. |
| CAC-04c | FA 3.1 (límite superior) | Añadir 25 unidades del Alicate. | Se acepta: 25 × 8,75 € = **218,75 €**. |
| CAC-05 | FA 4 | Abrir el catálogo, añadir 1 Kit de limpieza y quitarlo. | *Finalizar compra* está deshabilitado al inicio, se habilita con un accesorio y vuelve a deshabilitarse al quitarlo. Total **0,00 €**. |
| CAC-06 | FA 5 | Añadir 1 Espátula y 1 Termistor y finalizar. En la confirmación cambiar la Espátula a 4 unidades. | El total inicial es **12,10 €**. Tras el cambio, subtotal de la Espátula **23,60 €**, Termistor **6,20 €** y total **29,80 €**, sin recargar la página. |
| CAC-07a | FA 7.1 | Con 1 Espátula en la confirmación, rellenar todo salvo el nombre y confirmar. | Sigue en la confirmación con *Introduce tu nombre.* Se conservan los demás datos y la línea de la Espátula. |
| CAC-07b | FA 7.1 | Igual sin apellidos. | *Introduce tus apellidos.* y se conservan los datos. |
| CAC-07c | FA 7.1 | Igual sin dirección de envío. | *Introduce la dirección de envío.* y se conservan los datos. |
| CAC-07d | FA 7.1 | Igual sin número de teléfono. | *Introduce el número de teléfono.* y se conservan los datos. |
| CAC-07e | FA 7.1 | Igual sin método de pago. | *Selecciona un método de pago.* y se conservan los datos. |
| CAC-08 | FA 7.2 | Con 1 Espátula en la confirmación, cambiarla a 3 unidades, rellenar los datos y pulsar *Modificar accesorios*. Añadir 1 Kit de limpieza y finalizar de nuevo. | Se vuelve al catálogo con la Espátula a 3 unidades (**17,70 €**) en el carrito. Al volver a la confirmación los cinco datos se conservan, la Espátula sigue con 3 unidades, el Kit entra con 1 y el total es **27,69 €**. |
| CAC-09 | FA 7.3 | Filtrar por `acero`, añadir todo el stock disponible de la Boquilla de Acero (N unidades) y finalizar. Rellenar los datos. Otro cliente compra 1 unidad por la API. Pulsar *Confirmar y pagar*. | La API rechaza la compra. Se vuelve a la selección con el aviso *No hay suficiente stock para el accesorio 'Boquilla de Acero Endurecido 0.6mm'. Stock disponible: N−1…*. El carrito conserva la Boquilla con N unidades y se puede volver a finalizar tras corregirla. |

## Registro de ejecución

Ejecución local del 9 de diciembre de 2026 (.NET 10, Chromium 158 en modo *headless*, SQLite en memoria), antes de registrar el commit de la automatización.

| Informe | Casos | Ejecuciones correctas | Fallos |
|---|---|---:|---:|
| `compras-accesorios-ui.trx` | CAC-00 (tres rutas), CAC-01, CAC-02, CAC-03a a CAC-03e, CAC-04a a CAC-04c, CAC-05, CAC-06, CAC-07a a CAC-07e, CAC-08 y CAC-09 | 22 | 0 |

Se ejecutó dos veces seguidas sin reiniciar la API (la segunda con el stock ya modificado por la primera) con el mismo resultado. CAC-02 usó la API controlada del puerto 5181 y el resto la API real.
