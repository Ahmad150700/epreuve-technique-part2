using System.Net;
using System.Text.Json;

namespace EpreuveTechnique_Part2.Http;

/// <summary>
/// Client HTTP minimaliste pour récupérer du JSON en liste typée.
/// Gère la désérialisation et quelques codes de statut courants.
/// </summary>
internal sealed class HttpJsonClient
{
    private readonly HttpClient _http;

    // Options JSON "web" : casse insensible, correspond au format des APIs REST usuelles.
    private static readonly JsonSerializerOptions Opts = new(JsonSerializerDefaults.Web)
    {
        PropertyNameCaseInsensitive = true
    };

    public HttpJsonClient(HttpClient http) => _http = http;

    /// <summary>
    /// GET vers l'URL donnée et désérialisation en List&lt;T&gt; (retourne une liste vide en cas d'erreur/404/204).
    /// </summary>
    public async Task<List<T>> GetListAsync<T>(string url, CancellationToken ct)
    {
        try
        {
            using var resp = await _http.GetAsync(url, HttpCompletionOption.ResponseHeadersRead, ct);

            // Cas sans contenu ou introuvable → on renvoie une liste vide pour simplifier l'appelant.
            if (resp.StatusCode == HttpStatusCode.NotFound ||
                resp.StatusCode == HttpStatusCode.NoContent)
                return new List<T>(0);

            if (!resp.IsSuccessStatusCode)
                return new List<T>(0);

            // Désérialisation streaming (évite de charger tout en mémoire avant).
            await using var s = await resp.Content.ReadAsStreamAsync(ct);
            var data = await JsonSerializer.DeserializeAsync<List<T>>(s, Opts, ct);
            return data ?? new List<T>(0);
        }
        catch (OperationCanceledException) { throw; } // respecte l'annulation
        catch
        {
            // Tolérance aux erreurs réseau/JSON : l'appelant gère une liste vide.
            return new List<T>(0);
        }
    }
}
