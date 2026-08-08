using System.Text;
using System.Text.Json;
using EcoPuntos.API.DTOs;

namespace EcoPuntos.API.Services;

/// <summary>
/// Servicio responsable de comunicarse con la API de Groq (modelo llama-3.1-8b-instant)
/// para generar recomendaciones de reciclaje/desecho por tipo de residuo.
///
/// IMPORTANTE: a solicitud del profesor, el modelo NO debe devolver texto plano.
/// Se le exige (vía "response_format": "json_object" + prompt del sistema) que responda
/// siempre con un JSON estructurado en 5 campos: preparación, separación, almacenamiento,
/// riesgos y disposición final. Ese JSON se deserializa a <see cref="RecomendacionIADto"/>.
/// </summary>
public class GroqService
{
    private readonly HttpClient _httpClient;
    private readonly IConfiguration _configuration;
    private readonly ILogger<GroqService> _logger;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public GroqService(HttpClient httpClient, IConfiguration configuration, ILogger<GroqService> logger)
    {
        _httpClient = httpClient;
        _configuration = configuration;
        _logger = logger;
    }

    public async Task<RecomendacionIADto> AnalizarResiduoAsync(string nombreResiduo, string categoria)
    {
        // La API Key se lee desde User Secrets (Development) / variables de entorno (Producción),
        // nunca desde appsettings.json en texto plano. Ver README, sección "Configuración".
        var apiKey = _configuration["Groq:ApiKey"];
        var model = _configuration["Groq:Model"] ?? "llama-3.1-8b-instant";
        var endpoint = _configuration["Groq:BaseUrl"] ?? "https://api.groq.com/openai/v1/chat/completions";

        if (string.IsNullOrWhiteSpace(apiKey) || apiKey == "TU_API_KEY_AQUI")
        {
            _logger.LogWarning("Groq API key no configurada. Se omite la llamada a la IA.");
            return ServicioNoDisponible("Clave API de Groq no configurada. Configúrala con 'dotnet user-secrets set \"Groq:ApiKey\" \"<tu-key>\"'.");
        }

        const string systemPrompt =
            "Eres un asistente experto en sostenibilidad y reciclaje para el ODS 12. " +
            "Debes responder ÚNICAMENTE con un objeto JSON válido, sin texto adicional, sin markdown " +
            "y sin explicaciones fuera del JSON. El JSON debe tener EXACTAMENTE estas 5 claves, todas " +
            "como strings en español, cada una con una recomendación breve y concreta (1-2 frases):\n" +
            "{\n" +
            "  \"preparacion\": string,\n" +
            "  \"separacion\": string,\n" +
            "  \"almacenamiento\": string,\n" +
            "  \"riesgos\": string,\n" +
            "  \"disposicionFinal\": string\n" +
            "}";

        var requestBody = new
        {
            model,
            messages = new object[]
            {
                new { role = "system", content = systemPrompt },
                new
                {
                    role = "user",
                    content = $"Genera la recomendación estructurada para el siguiente residuo: " +
                              $"'{nombreResiduo}' de categoría '{categoria}'."
                }
            },
            temperature = 0.4,
            max_tokens = 400,
            response_format = new { type = "json_object" }
        };

        using var request = new HttpRequestMessage(HttpMethod.Post, endpoint);
        request.Headers.Add("Authorization", $"Bearer {apiKey}");
        request.Content = new StringContent(
            JsonSerializer.Serialize(requestBody),
            Encoding.UTF8,
            "application/json");

        try
        {
            using var response = await _httpClient.SendAsync(request);

            if (!response.IsSuccessStatusCode)
            {
                var errorBody = await response.Content.ReadAsStringAsync();
                _logger.LogWarning(
                    "Groq API respondió con error {StatusCode}: {Body}",
                    response.StatusCode, errorBody);
                return ServicioNoDisponible($"Servicio de IA no disponible (Código HTTP: {(int)response.StatusCode}).");
            }

            var responseJson = await response.Content.ReadAsStringAsync();
            using var doc = JsonDocument.Parse(responseJson);

            var contenido = doc.RootElement
                .GetProperty("choices")[0]
                .GetProperty("message")
                .GetProperty("content")
                .GetString();

            if (string.IsNullOrWhiteSpace(contenido))
                return ServicioNoDisponible("La IA no devolvió contenido.");

            try
            {
                var recomendacion = JsonSerializer.Deserialize<RecomendacionIADto>(contenido, JsonOptions);
                return recomendacion ?? ServicioNoDisponible("La IA devolvió un JSON vacío o inválido.");
            }
            catch (JsonException ex)
            {
                _logger.LogError(ex, "La respuesta de Groq no pudo parsearse como JSON estructurado: {Contenido}", contenido);
                return ServicioNoDisponible("La IA no devolvió un JSON válido en este intento. Vuelve a intentarlo.");
            }
        }
        catch (TaskCanceledException)
        {
            _logger.LogWarning("Tiempo de espera agotado al llamar a Groq API.");
            return ServicioNoDisponible("Servicio de IA no disponible: tiempo de espera agotado.");
        }
        catch (HttpRequestException ex)
        {
            _logger.LogError(ex, "Error de red al llamar a Groq API.");
            return ServicioNoDisponible("Servicio de IA no disponible temporalmente. El resto de la API funciona con normalidad.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error inesperado al procesar la respuesta de Groq API.");
            return ServicioNoDisponible("Servicio de IA no disponible temporalmente. El resto de la API funciona con normalidad.");
        }
    }

    /// <summary>
    /// Mantiene la respuesta siempre estructurada (mismo contrato JSON) incluso cuando
    /// el servicio de IA falla, en vez de devolver un string plano de error.
    /// </summary>
    private static RecomendacionIADto ServicioNoDisponible(string mensaje) => new()
    {
        Preparacion = mensaje,
        Separacion = mensaje,
        Almacenamiento = mensaje,
        Riesgos = mensaje,
        DisposicionFinal = mensaje
    };
}
