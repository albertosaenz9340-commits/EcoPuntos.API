using EcoPuntos.API.Data;
using EcoPuntos.API.Services;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// ---- Servicios ----

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("DefaultConnection")));

builder.Services.AddHttpClient<GroqService>(client =>
{
    client.Timeout = TimeSpan.FromSeconds(30);
});

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new Microsoft.OpenApi.Models.OpenApiInfo
    {
        Title = "EcoPuntos.API",
        Version = "v1",
        Description = "API integradora para el ODS 12 (Producción y consumo responsables). " +
                      "Gestiona puntos de reciclaje y residuos, e integra la API de Groq " +
                      "(llama-3.1-8b-instant) para generar recomendaciones de reciclaje con IA.",
    });
});

builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
    {
        policy.AllowAnyOrigin()
              .AllowAnyMethod()
              .AllowAnyHeader();
    });
});

var app = builder.Build();

// ---- Creación automática de la base de datos (y datos semilla) al iniciar ----
// Nota: se usa EnsureCreated() para simplificar la demo sin depender de archivos
// de migración pre-generados. Para un flujo de producción con evolución de esquema,
// reemplazar por migraciones reales: `dotnet ef migrations add Initial` y `db.Database.Migrate()`.
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.EnsureCreated();
}

// ---- Middleware pipeline ----

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/swagger/v1/swagger.json", "EcoPuntos.API v1");
        options.RoutePrefix = "swagger";
    });
}

app.UseCors();
app.UseHttpsRedirection();
app.UseAuthorization();
app.MapControllers();

app.Run();
