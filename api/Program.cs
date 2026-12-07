using System.Text;
using EnviosExpress.API.Data;
using EnviosExpress.API.Dtos;
using EnviosExpress.API.Infraestructura;
using EnviosExpress.API.Repositories;
using EnviosExpress.API.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;

CargarArchivoEnv();

var builder = WebApplication.CreateBuilder(args);

string servidorDb = builder.Configuration["DB_SERVER"] ?? "localhost";
string nombreDb = builder.Configuration["DB_NAME"] ?? "EnviosExpressDB";
string usuarioDb = builder.Configuration["DB_USER"];
string passwordDb = builder.Configuration["DB_PASSWORD"];

if (!string.IsNullOrWhiteSpace(usuarioDb) && !string.IsNullOrWhiteSpace(passwordDb))
{
    builder.Configuration["ConnectionStrings:EnviosExpressDB"] =
        $"Server={servidorDb};Database={nombreDb};User Id={usuarioDb};Password={passwordDb};TrustServerCertificate=True";
}

// ---------------------------------------------------------------
// 1. CONTROLADORES Y JSON
// ---------------------------------------------------------------
// PropertyNamingPolicy = null => el JSON usa los mismos nombres de las
// propiedades de C# (IdRemitente, Nombre...). Así Windows Forms y el sitio
// web leen exactamente los mismos nombres que ya usaba el Proyecto #1.
builder.Services.AddControllers()
    .AddJsonOptions(opciones => opciones.JsonSerializerOptions.PropertyNamingPolicy = null)
    .ConfigureApiBehaviorOptions(opciones =>
    {
        // Cuando un DTO no pasa las validaciones ([Required], [Range]...),
        // respondemos siempre con el mismo formato: { "Mensaje": "..." }
        opciones.InvalidModelStateResponseFactory = contexto =>
        {
            IEnumerable<string> errores = contexto.ModelState.Values
                .SelectMany(valor => valor.Errors)
                .Select(error => string.IsNullOrEmpty(error.ErrorMessage)
                    ? "Hay datos con formato inválido."
                    : error.ErrorMessage);

            return new BadRequestObjectResult(new MensajeDto(string.Join(" ", errores.Distinct())));
        };
    });

// ---------------------------------------------------------------
// 2. CONFIGURACIÓN DE POLÍTICAS (horarios, feriados, tarifa por km...)
// ---------------------------------------------------------------
builder.Services.Configure<PoliticasEnvio>(builder.Configuration.GetSection("Politicas"));

// ---------------------------------------------------------------
// 3. ACCESO A DATOS (ADO.NET) Y SERVICIOS
// ---------------------------------------------------------------
builder.Services.AddSingleton<Db>();

builder.Services.AddScoped<UsuariosRepository>();
builder.Services.AddScoped<ZonasRepository>();
builder.Services.AddScoped<ServiciosRepository>();
builder.Services.AddScoped<SucursalesRepository>();
builder.Services.AddScoped<RepartidoresRepository>();
builder.Services.AddScoped<RemitentesRepository>();
builder.Services.AddScoped<DestinatariosRepository>();
builder.Services.AddScoped<EnviosRepository>();
builder.Services.AddScoped<SeguimientoRepository>();
builder.Services.AddScoped<CotizacionesRepository>();
builder.Services.AddScoped<ReportesRepository>();
builder.Services.AddScoped<BitacoraRepository>();

builder.Services.AddScoped<TokenService>();
builder.Services.AddScoped<TiempoEntregaService>();
builder.Services.AddScoped<CotizacionService>();
builder.Services.AddScoped<NotificacionesService>();
builder.Services.AddSingleton<ExportadorReportes>();

// HttpClient para llamar a Google Maps Routes API desde el backend
builder.Services.AddHttpClient<GoogleMapsService>(cliente => cliente.Timeout = TimeSpan.FromSeconds(10));

// ---------------------------------------------------------------
// 4. SEGURIDAD: AUTENTICACIÓN CON JWT Y ROLES
// ---------------------------------------------------------------
string claveJwt = builder.Configuration["Jwt:Clave"] ?? "";
if (Encoding.UTF8.GetByteCount(claveJwt) < 32)
{
    throw new InvalidOperationException("La clave Jwt:Clave de appsettings.json debe tener al menos 32 caracteres.");
}

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(opciones =>
    {
        // Usamos nombres de claims cortos y propios ("id", "usuario", "rol")
        opciones.MapInboundClaims = false;

        opciones.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = builder.Configuration["Jwt:Emisor"],
            ValidateAudience = true,
            ValidAudience = builder.Configuration["Jwt:Audiencia"],
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromMinutes(1),
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(claveJwt)),
            NameClaimType = "usuario",
            RoleClaimType = "rol"   // [Authorize(Roles = "Admin")] lee este claim
        };

        // Respuestas 401 y 403 con el mismo formato { "Mensaje": "..." }
        opciones.Events = new JwtBearerEvents
        {
            OnChallenge = async contexto =>
            {
                contexto.HandleResponse();
                contexto.Response.StatusCode = StatusCodes.Status401Unauthorized;
                await contexto.Response.WriteAsJsonAsync(
                    new MensajeDto("Debe iniciar sesión o su sesión expiró."));
            },
            OnForbidden = async contexto =>
            {
                contexto.Response.StatusCode = StatusCodes.Status403Forbidden;
                await contexto.Response.WriteAsJsonAsync(
                    new MensajeDto("Su rol no tiene permiso para realizar esta acción."));
            }
        };
    });

builder.Services.AddAuthorization();

// ---------------------------------------------------------------
// 5. CORS: permite que el sitio web (otro puerto) llame a la API
// ---------------------------------------------------------------
string[] origenesPermitidos = builder.Configuration.GetSection("Cors:Origenes").Get<string[]>() ?? new string[0];
builder.Services.AddCors(opciones =>
{
    opciones.AddPolicy("SitioWeb", politica => politica
        .WithOrigins(origenesPermitidos)
        .AllowAnyHeader()
        .AllowAnyMethod()
        .WithExposedHeaders("Content-Disposition"));   // para descargar reportes con su nombre
});

// ---------------------------------------------------------------
// 6. SWAGGER (documentación y pruebas de la API)
// ---------------------------------------------------------------
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(opciones =>
{
    opciones.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "Envíos Express API",
        Version = "v1",
        Description = "API REST compartida por la aplicación de escritorio y el sitio web. " +
                      "1) Ejecute POST /api/auth/login  2) Copie el Token  3) Pulse Authorize y péguelo."
    });

    opciones.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Pegue solo el token (sin escribir la palabra Bearer)."
    });

    opciones.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer" }
            },
            new string[0]
        }
    });

    // Muestra en Swagger los comentarios /// escritos en los controladores
    string archivoXml = Path.Combine(AppContext.BaseDirectory, "EnviosExpress.API.xml");
    if (File.Exists(archivoXml))
    {
        opciones.IncludeXmlComments(archivoXml);
    }
});

// Licencia gratuita de QuestPDF (uso académico / ingresos menores a 1 millón USD)
QuestPDF.Settings.License = QuestPDF.Infrastructure.LicenseType.Community;

// ---------------------------------------------------------------
// 7. TUBERÍA DE PETICIONES (el orden importa)
// ---------------------------------------------------------------
var app = builder.Build();

app.UseMiddleware<ManejoErroresMiddleware>();   // traduce errores a JSON entendible

// Swagger queda activo siempre porque es un proyecto académico y se usa en la demostración
app.UseSwagger();
app.UseSwaggerUI(opciones => opciones.DocumentTitle = "Envíos Express API");

app.UseCors("SitioWeb");
app.UseAuthentication();   // ¿quién es? (lee el token)
app.UseAuthorization();    // ¿tiene permiso? (revisa el rol)

app.MapControllers();
app.MapGet("/", () => Results.Redirect("/swagger")).ExcludeFromDescription();

app.Run();

static void CargarArchivoEnv()
{
    DirectoryInfo directorio = new(Directory.GetCurrentDirectory());

    while (directorio != null)
    {
        string rutaEnv = Path.Combine(directorio.FullName, ".env");
        if (File.Exists(rutaEnv))
        {
            foreach (string linea in File.ReadAllLines(rutaEnv))
            {
                string entrada = linea.Trim();
                if (entrada.Length == 0 || entrada.StartsWith('#')) continue;

                int separador = entrada.IndexOf('=');
                if (separador <= 0) continue;

                string clave = entrada[..separador].Trim();
                string valor = entrada[(separador + 1)..].Trim().Trim('"', '\'');
                if (!string.IsNullOrWhiteSpace(clave) && Environment.GetEnvironmentVariable(clave) == null)
                {
                    Environment.SetEnvironmentVariable(clave, valor);
                }
            }
            return;
        }

        directorio = directorio.Parent;
    }
}
