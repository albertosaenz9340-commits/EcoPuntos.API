🔗 [Ver video/demo](https://drive.google.com/file/d/14ET20eX-oARaBC5pVGqryqvIKOblxUfr/view?usp=sharing)

# EcoPuntos.API

Web API en **.NET 8 / C#** que aborda el **ODS 12 (Producción y consumo responsables)**, permitiendo gestionar puntos de reciclaje y sus residuos aceptados, e integrando la **API de Groq** (`llama-3.1-8b-instant`) para generar recomendaciones inteligentes de reciclaje.

## Equipo de desarrollo

- **Alberto Mario Saenz Molina**
- **Josué Daniel Castro Taborda**
- **Jesus David García Mendoza**
- **Gustavo Junior Barros Thalliens**

## Stack

| Componente     | Tecnología                                |
|----------------|--------------------------------------------|
| Framework      | .NET 8 Web API                            |
| Base de datos  | SQLite (Entity Framework Core, Code First)|
| IA             | Groq API — modelo `llama-3.1-8b-instant`  |
| Documentación  | Swagger / OpenAPI                         |

## Estructura del proyecto

```
EcoPuntos.API/
├── Controllers/
│   ├── ResiduosController.cs        # CRUD de residuos + endpoint de análisis IA
│   └── PuntosReciclajeController.cs # CRUD de puntos de reciclaje
├── Data/
│   └── AppDbContext.cs              # DbContext + relaciones + seed data
├── DTOs/
│   └── ResiduoDtos.cs               # DTOs de entrada/salida (evitan ciclos JSON)
├── Models/
│   ├── PuntoReciclaje.cs
│   └── Residuo.cs
├── Services/
│   └── GroqService.cs               # Cliente HTTP hacia la API de Groq
├── Properties/
│   └── launchSettings.json
├── Program.cs
├── appsettings.json
├── appsettings.Development.json
├── EcoPuntos.API.http               # Peticiones de prueba (REST Client)
└── EcoPuntos.API.csproj             # Incluye <UserSecretsId> para la API Key (ver Configuración)
```

> **Nota:** la estructura de carpetas no cambió respecto a la entrega anterior. Los cambios de esta iteración son internos: `GroqService.cs` ahora exige respuesta JSON estructurada, `ResiduoDtos.cs` tiene un nuevo `RecomendacionIADto`, y la API Key salió de `appsettings.json` hacia User Secrets.

## Modelo de datos

**PuntoReciclaje** (1) → (N) **Residuo**

- `PuntoReciclaje`: Id, Nombre, Dirección, Ciudad, `ResiduosAceptados` (colección).
- `Residuo`: Id, Nombre, Categoría, EsReciclable, `PuntoReciclajeId` (FK).

La base de datos se crea automáticamente al arrancar la aplicación (`EnsureCreated`), incluyendo 2 puntos de reciclaje y 4 residuos de ejemplo (seed data), por lo que **no es necesario ejecutar migraciones** para la demo. Para un flujo con evolución real de esquema, sustituir por migraciones EF (`dotnet ef migrations add Initial`).

## Configuración

`appsettings.json` **ya no contiene la API Key** (queda vacía a propósito). El proyecto usa **User Secrets de .NET** para credenciales locales, siguiendo la observación del profesor de no dejar la clave en texto plano dentro del repositorio.

El `.csproj` ya trae un `<UserSecretsId>` configurado, así que solo hace falta setear el valor:

```bash
dotnet user-secrets set "Groq:ApiKey" "gsk_tu_clave_real_aqui"
dotnet user-secrets set "Groq:Model" "llama-3.1-8b-instant"
dotnet user-secrets set "Groq:BaseUrl" "https://api.groq.com/openai/v1/chat/completions"
```

Esto guarda los valores fuera del proyecto (en `%APPDATA%\Microsoft\UserSecrets\<UserSecretsId>\secrets.json` en Windows), por lo que **nunca se sube a Git** ni queda expuesta en `appsettings.json`.

Para producción (Railway, Azure, etc.) usar variables de entorno en vez de secrets locales:

```bash
Groq__ApiKey=gsk_...
```

> Si la clave no está configurada, el endpoint `/analizar` sigue respondiendo `200 OK` con un JSON estructurado donde cada campo (`preparacion`, `separacion`, etc.) trae el mismo mensaje de aviso — nunca rompe el contrato de la API ni el resto de los endpoints.

## Cómo ejecutar

```bash
dotnet restore
dotnet run
```

Luego abre: `http://localhost:5000/swagger`

## Endpoints

### Residuos (`/api/residuos`)

| Método | Ruta                           | Descripción                                 |
|--------|---------------------------------|----------------------------------------------|
| GET    | `/api/residuos`                | Lista todos los residuos                     |
| GET    | `/api/residuos/{id}`           | Obtiene un residuo por id                    |
| POST   | `/api/residuos`                | Crea un nuevo residuo                        |
| PUT    | `/api/residuos/{id}`           | Actualiza un residuo existente               |
| DELETE | `/api/residuos/{id}`           | Elimina un residuo                           |
| POST   | `/api/residuos/{id}/analizar`  | Genera recomendación estructurada vía Groq   |

### Puntos de reciclaje (`/api/puntosreciclaje`)

| Método | Ruta                          | Descripción                                     |
|--------|--------------------------------|----------------------------------------------------|
| GET    | `/api/puntosreciclaje`        | Lista todos los puntos                             |
| GET    | `/api/puntosreciclaje/{id}`   | Obtiene un punto (con sus residuos aceptados)      |
| POST   | `/api/puntosreciclaje`        | Crea un nuevo punto de reciclaje                   |
| PUT    | `/api/puntosreciclaje/{id}`   | Actualiza un punto de reciclaje                    |
| DELETE | `/api/puntosreciclaje/{id}`   | Elimina un punto (borra sus residuos en cascada)   |

## Ejemplo — respuesta de `/analizar`

A pedido del profesor, la IA **ya no devuelve texto plano**: siempre responde en un JSON estructurado con 5 campos fijos (preparación, separación, almacenamiento, riesgos y disposición final).

```
POST /api/residuos/1/analizar
```

```json
{
  "residuoId": 1,
  "nombre": "Botella PET",
  "categoria": "Plástico",
  "recomendacion": {
    "preparacion": "Enjuaga el envase para retirar residuos de líquido.",
    "separacion": "Retira la tapa y la etiqueta; van en categorías distintas.",
    "almacenamiento": "Aplástala y guárdala en una bolsa separada de otros materiales.",
    "riesgos": "Si se mezcla con orgánicos puede contaminar el resto del lote reciclable.",
    "disposicionFinal": "Deposítala en el contenedor de plásticos del EcoPunto más cercano."
  }
}
```

Esto se logra combinando `"response_format": { "type": "json_object" }` en la petición a Groq con un *system prompt* que exige devolver solo JSON con esas 5 claves exactas, y deserializando la respuesta directamente a `RecomendacionIADto`.

## Guía de demo en vivo (3–5 minutos)

1. Ejecutar `dotnet run` y abrir `http://localhost:5000/swagger`.
2. Probar `GET /api/residuos` → validar el seed data inicial.
3. Probar `POST /api/residuos` creando un elemento nuevo (ej. *"Aceite de cocina quemado"*).
4. Probar `POST /api/residuos/{id}/analizar` → mostrar la respuesta en tiempo real de Groq (Llama 3.1).
5. Probar un caso de error `GET /api/residuos/999` → demostrar el `404 Not Found` limpio.

También puedes usar `EcoPuntos.API.http` (extensión REST Client de VS Code) para ejecutar estas mismas pruebas sin salir del editor.

## Estado del taller

Siguiendo la recomendación del profesor de documentar en paralelo al avance, este es el estado actual:

**✅ Definido y funcionando**
- CRUD completo de `Residuo` y `PuntoReciclaje`.
- Relación 1:N modelada y con seed data para demo.
- Integración con Groq devolviendo **JSON estructurado** (preparación, separación, almacenamiento, riesgos, disposición final) en vez de texto plano.
- API Key manejada con **User Secrets** (fuera del control de versiones).
- Manejo controlado de errores (`404`, `400`) y respuesta consistente aun si la IA falla.
- Documentación Swagger/OpenAPI y `EcoPuntos.API.http` para pruebas.

**🔲 Pendiente / a definir**
- Autenticación y autorización (por ahora todos los endpoints son públicos).
- Migraciones EF Core reales (`dotnet ef migrations add Initial`) en vez de `EnsureCreated()`, si el esquema va a evolucionar.
- Pruebas unitarias/integración (aún no hay proyecto de tests).
- Despliegue final (Railway u otro) y su respectiva variable de entorno `Groq__ApiKey`.
- Definir si se agregan más categorías de residuo predefinidas o un catálogo cerrado en vez de texto libre.

## Casos de uso y demostración por integrante

Roles y ejecuciones específicas asignadas a cada integrante para la demostración en vivo del sistema.

### 1. Alberto Mario Saenz Molina — Arquitecto Backend & Integración de IA

**Funciones:**
- Diseño de la arquitectura general de la API (estructura de carpetas, capas y flujo de datos entre Controllers, Services y Data).
- Desarrollo de `GroqService.cs`: construcción del payload, envío de la petición HTTP, manejo de la API Key y parseo del JSON estructurado devuelto por `llama-3.1-8b-instant`.
- Implementación del endpoint `POST /api/residuos/{id}/analizar`.
- Configuración inicial del proyecto (`.csproj`, `Program.cs`, Swagger, User Secrets).

**Archivos y líneas clave:**
- `Services/GroqService.cs` — **archivo completo**. Fragmento más representativo (fuerza JSON estructurado):
  ```csharp
  response_format = new { type = "json_object" }
  ```
- `Controllers/ResiduosController.cs` — **líneas 125-143**, método `AnalizarResiduo`:
  ```csharp
  var recomendacion = await _groqService.AnalizarResiduoAsync(residuo.Nombre, residuo.Categoria);
  return Ok(new AnalisisResiduoResponseDto { ResiduoId = residuo.Id, Recomendacion = recomendacion });
  ```
- `DTOs/ResiduoDtos.cs` — **líneas 46-53**, clase `AnalisisResiduoResponseDto` (el "sobre" de la respuesta).

**Demostración — Gestión de Residuos Grasos y Análisis IA**

Registro vía `POST /api/residuos`:
```json
{
  "nombre": "Aceite de cocina usado",
  "categoria": "Aceites",
  "esReciclable": true,
  "puntoReciclajeId": 1
}
```
Ejecución de `POST /api/residuos/5/analizar` para consultar, mediante IA, la recomendación estructurada (preparación, almacenamiento y disposición final) del aceite usado.

### 2. Josué Daniel Castro Taborda — Desarrollador de Lógica de Negocio (Controllers)

**Funciones:**
- Desarrollo y prueba de los endpoints CRUD del recurso `Residuo`.
- Validación de reglas de negocio en el registro de residuos, asegurando la correcta asociación con su `PuntoReciclajeId`.
- Verificación de las respuestas HTTP (`200`, `201`, `400`) en los distintos escenarios de `ResiduosController`.

**Archivos y líneas clave:**
- `Controllers/ResiduosController.cs` — **líneas 25-118**, los 5 métodos CRUD (`GetResiduos`, `GetResiduo`, `CreateResiduo`, `UpdateResiduo`, `DeleteResiduo`). Fragmento representativo (líneas 56-79):
  ```csharp
  [HttpPost]
  public async Task<ActionResult<ResiduoResponseDto>> CreateResiduo(ResiduoRequestDto dto)
  {
      var puntoExiste = await _context.PuntosReciclaje.AnyAsync(p => p.Id == dto.PuntoReciclajeId);
      if (!puntoExiste) return BadRequest(new { mensaje = $"No existe un punto..." });
      ...
  }
  ```
- `DTOs/ResiduoDtos.cs` — **líneas 3-21**, clases `ResiduoResponseDto` y `ResiduoRequestDto`.

**Demostración — Gestión de Residuos Electrónicos (RAEE)**

Registro vía `POST /api/residuos`:
```json
{
  "nombre": "Batería alcalina AA",
  "categoria": "Electrónicos / Pilas",
  "esReciclable": true,
  "puntoReciclajeId": 2
}
```
Ejecución de `POST /api/residuos/{id}/analizar` para consultar el protocolo de aislamiento de terminales y entrega en puntos de recolección de pilas.

### 3. Jesus David García Mendoza — Desarrollador del Modelo de Datos y Persistencia

**Funciones:**
- Diseño de las entidades `PuntoReciclaje` y `Residuo`, y de la relación 1:N entre ambas dentro de `AppDbContext.cs`.
- Configuración de Entity Framework Core (Code First) con SQLite, incluyendo el seed data para pruebas y demostración.
- Construcción de los DTOs (`ResiduoRequestDto`, `ResiduoResponseDto`, `RecomendacionIADto`) para evitar ciclos de serialización JSON y estructurar la respuesta de la IA.

**Archivos y líneas clave:**
- `Models/PuntoReciclaje.cs` y `Models/Residuo.cs` — **archivos completos** (entidades + FK `PuntoReciclajeId`).
- `Data/AppDbContext.cs` — relación 1:N vía Fluent API:
  ```csharp
  modelBuilder.Entity<Residuo>()
      .HasOne(r => r.PuntoReciclaje)
      .WithMany(p => p.ResiduosAceptados)
      .HasForeignKey(r => r.PuntoReciclajeId);
  ```
- `DTOs/ResiduoDtos.cs` — **líneas 23-44**, clase `RecomendacionIADto` (los 5 campos que la IA debe devolver):
  ```csharp
  public class RecomendacionIADto
  {
      public string Preparacion { get; set; }
      public string Separacion { get; set; }
      public string Almacenamiento { get; set; }
      public string Riesgos { get; set; }
      public string DisposicionFinal { get; set; }
  }
  ```

**Demostración — Gestión de Materiales Reciclables de Vidrio**

Registro vía `POST /api/residuos`:
```json
{
  "nombre": "Frasco de mermelada de vidrio",
  "categoria": "Vidrio",
  "esReciclable": true,
  "puntoReciclajeId": 1
}
```
Ejecución de `POST /api/residuos/{id}/analizar` para verificar las recomendaciones de higienización y separación de componentes metálicos.

### 4. Gustavo Junior Barros Thalliens — Infraestructura, Validaciones y Control de Errores

**Funciones:**
- Desarrollo del controlador `PuntosReciclajeController.cs` (CRUD completo).
- Implementación de validaciones de integridad referencial: un residuo solo puede registrarse con un `PuntoReciclajeId` existente.
- Diseño del manejo controlado de errores en toda la API (`404 Not Found` y `400 Bad Request` con mensajes claros).

**Archivos y líneas clave:**
- `Controllers/PuntosReciclajeController.cs` — **archivo completo**.
- `Controllers/ResiduosController.cs` — validaciones puntuales de FK, **líneas 61-63 y 92-94**:
  ```csharp
  var puntoExiste = await _context.PuntosReciclaje.AnyAsync(p => p.Id == dto.PuntoReciclajeId);
  if (!puntoExiste) return BadRequest(new { mensaje = $"No existe un punto de reciclaje con id {dto.PuntoReciclajeId}." });
  ```
  y los `NotFound(...)` repartidos en cada método (línea 50, 90, 113, 132).
- `.gitignore` y `Properties/launchSettings.json`.

**Demostración — Gestión de Infraestructura y Control de Errores**

Registro de un nuevo punto de reciclaje vía `POST /api/puntosreciclaje`:
```json
{
  "nombre": "EcoPunto Prado",
  "direccion": "Carrera 54 #70-10",
  "ciudad": "Barranquilla"
}
```
- Validación de recurso no encontrado (`404`): `GET /api/residuos/999`.
- Validación de clave foránea inválida (`400`): intento de creación de un residuo con un `puntoReciclajeId` no registrado.

## Relación con el ODS 12

El proyecto apoya la meta de **producción y consumo responsables** al:
- Facilitar la ubicación de puntos de acopio y qué materiales acepta cada uno.
- Educar al usuario, mediante IA generativa, sobre la forma correcta de desechar o reciclar cada residuo, reduciendo la contaminación cruzada de materiales reciclables.
