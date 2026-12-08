# Envíos Express — Proyecto semestral de Desarrollo de Software V

Sistema de gestión de envíos con un sitio web (HTML, CSS y JavaScript propios,
sin plantillas) que consume una API REST en C# (ASP.NET Core, .NET 10)
conectada a SQL Server.

**Integrantes:** (escribir los nombres completos)

## Estructura del proyecto

- `web/`: sitio web (páginas HTML, carpetas `css/`, `js/` e `img/`).
- `api/`: API REST en C# (controladores, repositorios ADO.NET, JWT).
- `BaseDeDatos/`: scripts SQL Server.
- `iniciar-api.bat` y `iniciar-api.sh`: atajos para iniciar la API.
- `.env.example`: plantilla de la configuración de conexión.

## Requisitos

- .NET 10 SDK
- SQL Server (Express o Developer) en ejecución
- Visual Studio Code con la extensión Live Server
- Conexión a internet la primera vez (descarga los paquetes NuGet)

## Cómo ejecutarlo

### 1. Crear la base de datos
Ejecute `BaseDeDatos/EnviosExpress.sql` en SQL Server Management Studio (o Azure Data Studio). Crea la base `EnviosExpressDB`, sus tablas y los datos de prueba, incluidas las cotizaciones.

Si la base ya existe, elimínela antes: `DROP DATABASE EnviosExpressDB;`

### 2. Configurar la conexión
Por defecto la API usa autenticación de Windows contra `localhost` (la instancia
predeterminada de SQL Server). Si es su caso, no hace falta cambiar nada.

Si su SQL Server es otra instancia o usa usuario y contraseña, edite la cadena
`ConnectionStrings:EnviosExpressDB` en `api/appsettings.json`:

- Instancia con nombre y autenticación de Windows (en JSON la barra se escribe doble):

      "Server=localhost\\SQLEXPRESS;Database=EnviosExpressDB;Integrated Security=True;TrustServerCertificate=True"

- Usuario y contraseña de SQL Server:

      "Server=localhost;Database=EnviosExpressDB;User Id=su_usuario;Password=su_clave;TrustServerCertificate=True"

### 3. Iniciar la API
La API es un servidor: debe estar en ejecución mientras se usa el sitio.

- **Windows:** doble clic en `iniciar-api.bat` desde el Explorador de archivos
  (no desde Visual Studio Code). Si Windows muestra «Windows protegió su PC»,
  elija «Más información» y «Ejecutar de todos modos».
- **Linux:** active el permiso de ejecución de `iniciar-api.sh` (clic derecho,
  Properties, Permissions, «Allow executing file as program») y ejecútelo con
  «Run as a Program», o desde una terminal con `./iniciar-api.sh`.
- **Manual:** abra una terminal en `api/` y ejecute `dotnet run`.

Se abre una ventana de terminal que **debe permanecer abierta**. Cuando aparezca
`Now listening on: http://localhost:5080` la API está lista. Su documentación
interactiva está en http://localhost:5080/swagger. La primera ejecución tarda
más porque descarga y compila.

### 4. Abrir el sitio web
En Visual Studio Code, clic derecho sobre `web/index.html` y **Open with Live
Server**. El sitio debe abrirse desde el puerto 5500, que es el permitido por
la API (CORS):

- Si abrió la carpeta raíz del proyecto: http://127.0.0.1:5500/web/index.html
- Si abrió solo la carpeta `web/`: http://127.0.0.1:5500/index.html

## Usuarios de prueba

| Usuario    | Contraseña | Rol      |
|------------|------------|----------|
| admin      | admin123   | Admin    |
| operador   | oper123    | Operador |

## Páginas del sitio

- `index.html`: inicio público, con rastreo por guía, servicios y sucursales.
- `rastreo.html`: seguimiento público de un envío (no requiere sesión).
- `login.html`: inicio de sesión de empleados.
- `panel.html`: resumen con cifras, envíos por estado y alertas.
- `clientes.html`: CRUD de clientes (remitentes).
- `destinatarios.html`: CRUD de destinatarios.
- `envios.html`: registro, consulta, edición y cancelación de envíos.

## Problemas frecuentes

- **«No se pudo conectar con la API»:** la API no está en ejecución, se cerró su
  ventana o no usa el puerto 5080.
- **Error de CORS en la consola del navegador:** el sitio no se abrió desde
  `localhost:5500` o `127.0.0.1:5500`. Otro puerto se agrega en
  `api/appsettings.json`, sección `Cors`.
- **El `.bat` o el `.sh` se cierra o da error:** lea el mensaje en la ventana. Lo
  más común es que falte el .NET 10 SDK o que SQL Server no esté en ejecución.
- **Falla el inicio de sesión de SQL Server:** revise la cadena de conexión en `api/appsettings.json` y que el servicio de SQL Server esté en ejecución.
- **Cotización sin distancia:** la clave de Google Maps (`GoogleMaps:ApiKey` en
  `api/appsettings.json`) está vacía. El resto del sistema funciona igual.

## Tecnologías

ASP.NET Core Web API (.NET 10), SQL Server con ADO.NET, JWT, ClosedXML y
QuestPDF para los reportes, y HTML, CSS y JavaScript en el sitio web.