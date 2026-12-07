# Envíos Express — Proyecto semestral de Desarrollo de Software V

Sistema de gestión de envíos con un sitio web (HTML, CSS y JavaScript propios,
sin plantillas) que consume una API REST en C# (ASP.NET Core, .NET 10)
conectada a SQL Server.

**Integrantes:**
Keycy Martinez
María Pabón
Miguel Madrid
Erick Castillo

## Estructura del proyecto

- `web/`: sitio web (páginas HTML, carpeta `css/`, `js/` e `img/`).
- `api/`: API REST en C# (controladores, repositorios ADO.NET, JWT).
- `BaseDeDatos/`: scripts SQL Server.
- `.env.example`: plantilla de la configuración de conexión.

## Requisitos

- .NET 10 SDK
- SQL Server (Express o Developer) en ejecución
- Visual Studio Code con la extensión Live Server
- Conexión a internet la primera vez (descarga los paquetes NuGet)

## Cómo ejecutarlo

### 1. Crear la base de datos
Ejecute en SQL Server Management Studio (o Azure Data Studio), en este orden:

1. `BaseDeDatos/EnviosExpress.sql` (crea la base `EnviosExpressDB` con sus datos de prueba).
2. `BaseDeDatos/01_Cotizaciones.sql` (tabla de cotizaciones).

Si la base ya existe, elimínela antes: `DROP DATABASE EnviosExpressDB;`

### 2. Configurar la conexión
- Con SQL Server en `localhost` y autenticación de Windows no hace falta
  configurar nada.
- Con otra instancia o con usuario y contraseña, copie `.env.example` como
  `.env` y complete `DB_SERVER`, `DB_NAME`, `DB_USER` y `DB_PASSWORD`.
  Para una instancia con nombre use `localhost\SQLEXPRESS`.

### 3. Iniciar la API
Abra una terminal en la carpeta `api/` y ejecute:

    dotnet run

La API queda en http://localhost:5080 y su documentación interactiva en
http://localhost:5080/swagger. Debe permanecer en ejecución mientras se usa
el sitio. También se puede iniciar con el archivo `iniciar-api.bat`.

### 4. Abrir el sitio web
Abra la carpeta `web/` en Visual Studio Code, pulse **Go Live** y entre a
http://127.0.0.1:5500/index.html. El sitio debe abrirse desde el puerto 5500,
que es el permitido por la API (CORS).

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

- **"No se pudo conectar con la API":** la API no está en ejecución o no usa el
  puerto 5080.
- **Error de CORS en la consola del navegador:** el sitio no se abrió desde
  `localhost:5500` o `127.0.0.1:5500`. Otro puerto se agrega en
  `api/appsettings.json`, sección `Cors`.
- **Falla el inicio de sesión de SQL Server:** revise `.env` o el nombre de la instancia.
- **Cotización sin distancia:** la clave de Google Maps (`GoogleMaps:ApiKey` en
  `api/appsettings.json`) está vacía. El resto del sistema funciona igual.

## Tecnologías

ASP.NET Core Web API (.NET 10), SQL Server con ADO.NET, JWT, ClosedXML y
QuestPDF para los reportes, y HTML, CSS y JavaScript en el sitio web.