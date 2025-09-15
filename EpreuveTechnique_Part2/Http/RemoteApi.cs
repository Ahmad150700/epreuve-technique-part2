using System.Diagnostics;
using System.Text.Json;
using EpreuveTechnique_Part2.Interfaces;
using EpreuveTechnique_Part2.Models;
using EpreuveTechnique_Part2.Models.Dto;
using Microsoft.Extensions.Options;

namespace EpreuveTechnique_Part2.Http;

/// <summary>
/// Implémentation de IDataSource s'appuyant sur une API HTTP JSON distante.
/// </summary>
public sealed class RemoteApi : IDataSource
{
    private readonly HttpJsonClient _client;
    private readonly string _baseUrl;

    // Segments et noms de querystring utilisés par l'API.
    private const string SegInscriptions = "inscriptions";
    private const string SegNotes = "notes";
    private const string SegCours = "cours";
    private const string QMatricule = "matricule";
    private const string QMnemonique = "mnemonique";

    public RemoteApi(HttpClient http, IOptions<RemoteApiOptions> opt)
    {
        _client = new HttpJsonClient(http);
        _baseUrl = (opt.Value.BaseUrl ?? string.Empty).TrimEnd('/');
        // Vérifie que l'URL de base est bien configurée (assert en dev).
        Debug.Assert(_baseUrl.Length > 0, "RemoteApi:BaseUrl manquant");
        // Timeout par défaut si non défini, pour éviter des requêtes bloquantes.
        if (http.Timeout == default) http.Timeout = TimeSpan.FromSeconds(15);
    }

    /// <summary>
    /// Récupère les inscriptions (optionnellement filtrées par matricule) et mappe DTO → modèle.
    /// </summary>
    public async Task<IReadOnlyList<Inscription>> InscriptionsAsync(string? matricule, CancellationToken ct)
    {
        // Construction d'URL + appel HTTP + mapping DTO → modèle.
        var url = BuildUrl(_baseUrl, SegInscriptions, (QMatricule, matricule));
        var raw = await _client.GetListAsync<InscriptionDto>(url, ct);
        if (raw.Count == 0) return Array.Empty<Inscription>();

        var list = new List<Inscription>(raw.Count);
        for (int i = 0; i < raw.Count; i++)
        {
            var r = raw[i];

            // cours_json est reçu comme string JSON → on le désérialise en string[] (tolérant aux erreurs).
            string[] cours = Array.Empty<string>();
            if (!string.IsNullOrWhiteSpace(r.cours_json))
            {
                try { cours = JsonSerializer.Deserialize<string[]>(r.cours_json!) ?? Array.Empty<string>(); }
                catch { cours = Array.Empty<string>(); } // tolérant aux erreurs côté serveur
            }

            list.Add(new Inscription
            {
                matricule = r.matricule ?? string.Empty,
                nom = r.nom ?? string.Empty,
                prenom = r.prenom ?? string.Empty,
                annee = r.annee_etude,  // mapping d’un nom différent entre DTO et modèle
                cours_json = cours
            });
        }
        return list;
    }

    /// <summary>
    /// Récupère les notes (filtre possible par matricule et/ou mnemonique) et mappe DTO → modèle.
    /// </summary>
    public async Task<IReadOnlyList<Note>> NotesAsync(string? matricule, string? mnemonique, CancellationToken ct)
    {
        // Ajout conditionnel des paramètres de query s’ils sont non vides.
        var url = BuildUrl(_baseUrl, SegNotes, (QMatricule, matricule), (QMnemonique, mnemonique));
        var raw = await _client.GetListAsync<NoteDto>(url, ct);
        if (raw.Count == 0) return Array.Empty<Note>();

        var list = new List<Note>(raw.Count);
        for (int i = 0; i < raw.Count; i++)
        {
            var r = raw[i];
            list.Add(new Note
            {
                matricule = r.matricule ?? string.Empty,
                mnemonique = r.mnemonique ?? string.Empty,
                note = r.note
            });
        }
        return list;
    }

    /// <summary>
    /// Récupère le référentiel des cours (filtre possible par mnemonique) et mappe DTO → modèle.
    /// </summary>
    public async Task<IReadOnlyList<Cours>> CoursAsync(string? mnemonique, CancellationToken ct)
    {
        var url = BuildUrl(_baseUrl, SegCours, (QMnemonique, mnemonique));
        var raw = await _client.GetListAsync<CoursDto>(url, ct);
        if (raw.Count == 0) return Array.Empty<Cours>();

        var list = new List<Cours>(raw.Count);
        for (int i = 0; i < raw.Count; i++)
        {
            var r = raw[i];
            list.Add(new Cours
            {
                mnemonique = r.mnemonique ?? string.Empty,
                intitule = r.intitule ?? string.Empty,
                credit = r.credit,
                titulaire = r.titulaire ?? string.Empty
            });
        }
        return list;
    }

    /// <summary>
    /// Construit une URL en ajoutant les paramètres de query non vides.
    /// Exemple : BuildUrl("https://api", "notes", ("matricule","123"), ("mnemonique", null))
    ///           → "https://api/notes?matricule=123"
    /// </summary>
    private static string BuildUrl(string baseUrl, string seg, params (string key, string? val)[] qs)
    {
        var u = $"{baseUrl}/{seg}";
        var first = true;
        for (int i = 0; i < qs.Length; i++)
        {
            var (k, v) = qs[i];
            if (string.IsNullOrWhiteSpace(v)) continue;   // on n’écrit pas les paramètres vides
            u += first ? "?" : "&";
            u += k + "=" + Uri.EscapeDataString(v);
            first = false;
        }
        return u;
    }
}
