# Envios Express

Sistema académico para gestionar envios, clientes, destinatarios, sucursales,
seguimiento y reportes.

## Tecnologias

- ASP.NET Core Web API con .NET 10
- SQL Server
- HTML, CSS y JavaScript
- ClosedXML y QuestPDF para reportes

## Configuracion local

1. Cree la base de datos ejecutando `BaseDeDatos/EnviosExpress.sql`.
2. Copie `.env.example` como `.env`.
3. Configure `DB_SERVER`, `DB_NAME`, `DB_USER` y `DB_PASSWORD` en `.env`.
4. Ejecute la API desde `api/` con `dotnet run`.
5. Abra los archivos del directorio `web/` desde un servidor HTTP local.

El archivo `.env` contiene datos locales y esta excluido del repositorio.
