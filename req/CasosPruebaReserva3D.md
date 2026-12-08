# Casos de prueba funcionales de reserva de impresoras 3D

La numeración de flujos corresponde al enunciado del caso de uso. Salvo en RES-00, se parte de una sesión iniciada y un carrito vacío. Los casos usan los datos del [plan de pruebas](PlanPruebasReserva3D.md). Para facturación se usan Peter Jackson, Calle Mayor 12, Albacete y Bizum.

| ID | Origen | Pasos y datos | Resultado esperado |
|---|---|---|---|
| RES-00 | Precondición | Sin iniciar sesión, intentar acceder a Selección, Confirmación y Detalle usando sus URL. En Detalle, usar el identificador de una reserva inicial existente. | Se solicita iniciar sesión. Las vistas protegidas no muestran el catálogo, el formulario ni los datos de la reserva. |
| RES-01 | Flujo básico | Abrir Reservas 3D desde el menú. Comprobar el catálogo. Añadir Prusa MK4 y Elegoo Mars, continuar, introducir los datos válidos y confirmar con las duraciones iniciales. | El catálogo muestra nombre, modelo, tipo, descripción y ambas tarifas. Cada impresora entra al carrito con **1 hora**. Antes de confirmar se ve el total de **18,55 €**. La aplicación abre el detalle de la reserva recién creada. El detalle conserva los datos de facturación y pago, las impresoras y sus tarifas, las duraciones, los subtotales **8,25 €** y **10,30 €**, y el total **18,55 €**. |
| RES-02 | Alternativo 2.1 | Preparar un catálogo sin impresoras y abrir la selección sin filtros. | Se muestra el mensaje de que no hay impresoras. El catálogo no presenta filas y la opción de continuar está deshabilitada. |
| RES-03a | Alternativo 2.2 | Buscar por nombre `Prusa` con todos los tipos. | Solo aparece Prusa MK4. |
| RES-03b | Alternativo 2.2 | Buscar con nombre vacío y tipo `Resina`. | Solo aparece Elegoo Mars. |
| RES-03c | Alternativo 2.2 | Buscar por nombre `Prusa` y tipo `Resina`. | El resultado está vacío y se muestra el aviso. |
| RES-04 | Alternativo 5 | Abrir el catálogo, comprobar el carrito vacío, añadir Prusa MK4 y quitarla. | El botón para continuar está deshabilitado al inicio, se habilita con una impresora y vuelve a deshabilitarse al quitarla. El total final es **0,00 €**. |
| RES-05a | Alternativo 7.1 | Añadir Prusa MK4 y rellenar el formulario salvo el nombre. Pulsar Confirmar. | Se mantiene en Confirmación y se indica el error del nombre. Se conservan el resto de campos y la impresora. |
| RES-05b | Alternativo 7.1 | Repetir con los apellidos vacíos. | Se indica el error de apellidos. Se conservan los demás datos y la impresora. |
| RES-05c | Alternativo 7.1 | Repetir con la dirección vacía. | Se indica el error de dirección. Se conservan los demás datos y la impresora. |
| RES-05d | Alternativo 7.1 | Repetir sin seleccionar método de pago. | Se indica el error del método de pago. Se conservan los demás datos y la impresora. |
| RES-06 | Alternativo 7.2 | Seleccionar Prusa MK4. En Confirmación, cambiarla a 3 horas y rellenar los cuatro campos. Pulsar Modificar selección, añadir Elegoo Mars y continuar. | Se vuelve al catálogo. Al regresar a Confirmación, los cuatro campos conservan su valor, Prusa sigue a 3 horas y Elegoo entra a 1 hora. Total **19,05 €**. |
| RES-07 | Alternativo 7.3 | Seleccionar Prusa MK4. En Confirmación, recorrer las siete duraciones de la tabla inferior. Confirmar al finalizar con 3 horas. | El selector presenta las siete opciones acordadas. El subtotal y el total coinciden con la tabla para cada duración. Al confirmar con 3 horas, el detalle conserva las **3 horas** y los **8,75 €**. |
| RES-08 | Alternativo 7.4 | Seleccionar las dos impresoras y abrir Confirmación. Rellenar los cuatro campos y poner Prusa MK4 a 3 horas. Retirar Elegoo Mars del catálogo de prueba mientras sigue en el carrito. Pulsar Confirmar y continuar de nuevo desde el catálogo. | La API rechaza la reserva. La Web vuelve al catálogo con un aviso visible. Solo retira Elegoo Mars, conserva Prusa MK4 a 3 horas y mantiene los cuatro campos al volver a Confirmación. El total es **8,75 €**. |

## Resultados de duración para RES-07

| Duración | Subtotal de Prusa MK4 y total |
|---|---|
| 1 hora | 8,25 € |
| 2 horas | 8,50 € |
| 3 horas | 8,75 € |
| 4 horas | 9,00 € |
| 5 horas | 9,25 € |
| 1 día | 14,00 € |
| 2 días | 20,00 € |

## Registro de ejecución

Ejecución local del 8 de diciembre de 2026 sobre los cambios de la rama #162, antes de registrar el commit de automatización. Se utilizó .NET 10, Chrome 158 y SQLite en memoria para el entorno de la aplicación.

| Informe | Casos | Ejecuciones correctas | Fallos |
|---|---|---:|---:|
| `reservas-ui.trx` | RES-00 (tres rutas), RES-01, RES-03a a RES-03c, RES-04, RES-05a a RES-05d, RES-06 y RES-07 | 14 | 0 |
| `reservas-ui-controladas.trx` | RES-02 y RES-08 | 2 | 0 |
| Total | 14 casos documentados | 16 | 0 |

La batería ordinaria usó la API real. En RES-02 y RES-08, la API controlada permitió reproducir un catálogo vacío y la retirada de una impresora. Las comprobaciones de estos dos casos se ejecutaron en las páginas Blazor mediante Selenium.
