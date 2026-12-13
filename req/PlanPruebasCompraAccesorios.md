# Plan de pruebas funcionales de compra de accesorios para impresión 3D

## Objetivo y alcance

Verificar la precondición de inicio de sesión, el flujo básico y los flujos alternativos 2.1, 2.2, 3.1, 4, 5, 7.1, 7.2 y 7.3 del caso de uso *Comprar accesorios para impresión 3D* (Sprint 3). Las pruebas cubren las tres páginas Blazor del caso de uso: selección (`/comprasaccesorios/seleccionar`), confirmación (`/comprasaccesorios/crear`) y detalle (`/comprasaccesorios/detalle/{id}`). Los casos y sus resultados esperados están en [Casos de prueba de compra de accesorios](CasosPruebaCompraAccesorios.md).

## Técnicas de diseño

- **Cobertura de flujos.** Cada flujo alternativo del caso de uso tiene al menos un caso con identificador propio (`CAC-xx`). El flujo básico (CAC-01) recorre los siete pasos y comprueba lo que se envía y lo que se recupera en el detalle.
- **Particiones de equivalencia.** Catálogo con y sin accesorios con stock, filtros con resultados y vacíos, carrito con y sin accesorios, cada dato obligatorio ausente por separado y usuario con y sin sesión.
- **Valores límite.** Para las unidades de un accesorio (FA 3.1) se prueban 0 (por debajo del mínimo), el stock disponible (25, máximo válido) y stock + 1 (26, primer valor no válido).
- **Importes esperados.** Se calculan con los precios del conjunto de datos inicial. Por ejemplo, 2 espátulas a 5,90 € y 1 termistor a 6,20 € dan 11,80 € + 6,20 € = 18,00 €.

## Entorno y datos

- API y Web en modo `Development` con la base SQLite en memoria y los datos iniciales de `SeedData`. Cada vez que se reinicia la API se recupera el stock inicial.
- Usuario de pruebas `peter@uclm.es` (cliente en la API). La contraseña se pasa por variable de entorno y no se guarda en el repositorio.
- Datos de envío: Peter Jackson, Calle Mayor 12, Albacete, 600123456 y Bizum.
- Catálogo inicial con stock (ordenado por nombre):

| Accesorio | Categoría | Compatibilidad | Stock | Precio |
|---|---|---|---:|---:|
| Alicate de Corte de Precisión | Herramientas | Universal | 25 | 8,75 € |
| Base de Impresión PEI Magnética | Bases de impresión | Artillery Sidewinder X1, Artillery Genius | 19 | 25,99 € |
| Boquilla de Acero Endurecido 0.6mm | Boquillas | Bambu Lab P1S, Creality K1 | 30 | 9,95 € |
| Boquilla de Latón 0.4mm | Boquillas | Creality Ender 3, Prusa i3 | 148 | 4,50 € |
| Espátula de Retirada de Piezas | Herramientas | Universal | 40 | 5,90 € |
| Kit de Limpieza de Boquillas y Agujas | Kits de limpieza | Universal | 45 | 9,99 € |
| Termistor NTC 100K | Repuestos | E3D V6 Hotend | 80 | 6,20 € |

  El *Ventilador de Capa 4010* tiene stock 0 y no debe aparecer nunca (FA 2.1).
- **CAC-02 (FA 2.1, catálogo vacío)** necesita un entorno controlado: el propio test arranca una API de prueba en `http://127.0.0.1:5181` que devuelve un catálogo vacío, y se usa una segunda Web en el puerto 5175 que apunta a ella.
- **CAC-09 (FA 7.3)** usa la API real: el test compra una unidad directamente por HTTP mientras el usuario está en la confirmación, para que ya no haya stock suficiente.

## Automatización

- Proyecto `test/AppForSEII.UIT`, carpeta `ComprasAccesoriosUIT`, con Selenium y xUnit.
- Un *Page Object* por interfaz: `SeleccionarAccesoriosPage`, `ConfirmarCompraAccesoriosPage` y `DetalleCompraAccesoriosPage`, más `AccesoCompraAccesoriosPage` para el inicio de sesión. Todos heredan de `CompraAccesoriosPageObject` (que hereda de `PageObject`).
- La clase de pruebas `CrearCompraAccesorios_UIT` tiene un método por caso. El identificador va en un atributo `Trait("Caso", ...)` o, en los `Theory`, como primer dato de cada `InlineData`.
- Las aserciones comparan objetos esperados y observados con `Equals` (records con igualdad por valor).

## Criterio de finalización

Los dos documentos están en `req/`. Cada caso tiene una prueba automatizada identificable con aserciones y su resultado queda registrado en el documento de casos. Las pruebas unitarias de los métodos `GetAccesoriosParaCompra`, `GetCompraAccesorio` y `CreateCompraAccesorio` cubren el 100 % de líneas y ramas.

## Ejecución local en Windows

Desde la raíz del repositorio, en terminales CMD:

1. API real:

   ```cmd
   set "ASPNETCORE_ENVIRONMENT=Development"
   set "DBConnection2Use=SQLite"
   dotnet run --project src\AppForSEII.API\AppForSEII.API.csproj --no-launch-profile --urls http://localhost:5180
   ```

2. Web ordinaria (crea la cuenta de Peter al arrancar):

   ```cmd
   set "ASPNETCORE_ENVIRONMENT=Development"
   set "DBConnection2Use=SQLite"
   set "AppForSEIIAPIClient_URL=http://localhost:5180"
   set /p "ReservaPruebas__Password=Clave de peter@uclm.es: "
   ```

   ```cmd
   dotnet run --project src\AppForSEII.Web\AppForSEII.Web.csproj --no-launch-profile --urls http://localhost:5174
   ```

3. Web controlada (solo para CAC-02): repetir el paso 2 con `AppForSEIIAPIClient_URL=http://127.0.0.1:5181` y `--urls http://localhost:5175`.

4. Pruebas:

   ```cmd
   set /p "COMPRAS_UI_PASSWORD=Clave de peter@uclm.es: "
   ```

   ```cmd
   dotnet test test\AppForSEII.UIT\AppForSEII.UIT.csproj --filter "FullyQualifiedName~CrearCompraAccesorios_UIT" --logger "trx;LogFileName=compras-accesorios-ui.trx"
   ```

Para ejecutar solo los casos que usan la API real, añadir `&Entorno!=Controlado` al filtro.
