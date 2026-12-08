# Plan de pruebas funcionales de reserva de impresoras 3D

## Objetivo y alcance

Verificar la precondición de inicio de sesión, el flujo básico y los siete flujos alternativos del caso de uso de reserva de impresoras 3D del Sprint 3. La ejecución cubre las páginas Blazor de selección, confirmación y detalle. Los casos y resultados esperados se detallan en [Casos de prueba de reserva de impresoras 3D](CasosPruebaReserva3D.md). Los casos están vinculados a la tarea #162.

## Diseño

- **Cobertura de flujos.** Cada alternativa del enunciado tiene al menos un caso con identificador propio. El caso del flujo básico comprueba el contenido enviado y lo que se recupera en el detalle.
- **Particiones de equivalencia.** Se prueban resultados coincidentes y vacíos, carrito con y sin impresoras, cada campo obligatorio ausente y usuarios con y sin sesión.
- **Valores límite y valores enumerados.** Se comprueban los límites del intervalo de 1 a 5 horas y las opciones de 24 y 48 horas. Se documentan resultados por cada dato para poder automatizarlos como una prueba parametrizada.
- **Importes esperados.** Se calculan a partir de las tarifas del conjunto de prueba. Por ejemplo, 8,00 € de reserva y 0,25 € por hora durante tres horas dan 8,75 €.

## Entorno y datos

- Ejecutar la web y la API de desarrollo con los datos iniciales de SQLite. Usar el navegador y el controlador compatibles entre sí. Registrar las versiones y la revisión de Git en el resultado.
- Usar una cuenta de prueba existente en la web y en la API. Configurar su contraseña fuera del repositorio. Los datos de facturación y pagos son ficticios.
- Datos base: Prusa MK4 (MK4, Filamento, 8,00 € de reserva y 0,25 € por hora) y Elegoo Mars (Mars 4, Resina, 10,00 € de reserva y 0,30 € por hora). Cada prueba empieza con una sesión de navegador y un carrito nuevos.
- Usar un entorno aislado que permita controlar el catálogo en los casos RES-02 y RES-08. Para RES-02, preparar un catálogo vacío antes de navegar. Para RES-08, exponer inicialmente ambas impresoras y retirar una tras seleccionarla. La API debe rechazar su identificador al enviar el POST y omitirla del catálogo actualizado. Conservar la API real para el flujo básico y los casos ordinarios. Si se usa un doble de API en RES-02 o RES-08, registrar ese dato en el resultado e indicar que se valida la reacción de la web a la respuesta preparada.

## Automatización y evaluación

- Implementar las pruebas en `test/AppForSEII.UIT`. Incluir el identificador de cada caso en la prueba xUnit, mediante un atributo `Trait` o en el nombre del método. En una prueba parametrizada, asociar cada fila de datos con su identificador.
- Usar los objetos de página de selección, confirmación y detalle para interactuar con la web. Las aserciones del test deben comparar los resultados visibles con los resultados esperados. Para el detalle del flujo básico, comparar el objeto esperado y el observado con igualdad por valor.
- Un caso se considera superado si se observan todos sus resultados esperados. Registrar los casos superados, fallidos y pendientes. Indicar la causa si el navegador, el entorno o los datos impiden ejecutar un caso.
- Mantener las pruebas unitarias de los GET de impresoras y detalle y del POST de reserva en `test/AppForSEII.UT`. Recoger un informe actualizado con la cobertura de líneas y ramas por acción.

## Criterio de finalización

Los dos documentos quedan versionados en el repositorio. Cada caso del catálogo tiene una prueba automatizada e identificable, con aserciones y un resultado registrado. Toda desviación pendiente queda anotada con su alcance y causa.

## Ejecución local en Windows

Ejecutar los comandos desde la raíz del repositorio en terminales de tipo CMD. Se necesita .NET 10 y Chrome. Los cuatro procesos utilizan únicamente direcciones de loopback.

1. En la terminal de la API real, iniciar la base SQLite de pruebas:

   ```cmd
   set "ASPNETCORE_ENVIRONMENT=Development"
   set "DBConnection2Use=SQLite"
   dotnet run --project src\AppForSEII.API\AppForSEII.API.csproj --no-launch-profile --urls http://localhost:5180
   ```

2. En la terminal de la Web ordinaria, fijar los valores siguientes y ejecutar `set /p` en una línea separada. Usar la contraseña de Peter que figura en la inicialización de datos de la API. La Web crea su cuenta confirmada al arrancar en desarrollo con SQLite.

   ```cmd
   set "ASPNETCORE_ENVIRONMENT=Development"
   set "DBConnection2Use=SQLite"
   set "AppForSEIIAPIClient_URL=http://localhost:5180"
   set /p "ReservaPruebas__Password=Clave de la cuenta local de pruebas: "
   ```

   ```cmd
   dotnet run --project src\AppForSEII.Web\AppForSEII.Web.csproj --no-launch-profile --urls http://localhost:5174
   ```

3. En una segunda terminal de Web, repetir el paso anterior con `AppForSEIIAPIClient_URL=http://127.0.0.1:5181` y `--urls http://localhost:5175`. El propio test inicia y apaga la API controlada del puerto 5181. Mantener las dos Web y la API real en ejecución.

4. En la terminal de Selenium, ejecutar `set /p` en una línea separada e introducir la misma contraseña. Después ejecutar las dos baterías:

   ```cmd
   set /p "RESERVAS_UI_PASSWORD=Clave de la cuenta local de pruebas: "
   ```

   ```cmd
   dotnet test test\AppForSEII.UIT\AppForSEII.UIT.csproj --filter "FullyQualifiedName~CrearReserva_UIT&Entorno!=Controlado" --logger "trx;LogFileName=reservas-ui.trx"
   dotnet test test\AppForSEII.UIT\AppForSEII.UIT.csproj --filter "FullyQualifiedName~CrearReserva_UIT&Entorno=Controlado" --logger "trx;LogFileName=reservas-ui-controladas.trx"
   set "RESERVAS_UI_PASSWORD="
   ```

Los informes se generan en `test/AppForSEII.UIT/TestResults`. La batería ordinaria usa la API real con SQLite. Los casos RES-02 y RES-08 usan la API controlada de Selenium para comprobar la respuesta de las páginas Blazor al catálogo preparado.
