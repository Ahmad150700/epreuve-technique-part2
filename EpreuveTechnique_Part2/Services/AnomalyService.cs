using System.Collections.Frozen;
using EpreuveTechnique_Part2.Interfaces;
using EpreuveTechnique_Part2.Models;

namespace EpreuveTechnique_Part2.Services;

/// <summary>
/// Service métier : détecte des anomalies entre inscriptions, notes et référentiel cours.
/// </summary>
public class AnomalyService
{
    private readonly IDataSource _ds;

    // Codes d'anomalies produits.
    private const string T_NOTE_SANS_INSCRIPTION = "NOTE_SANS_INSCRIPTION";
    private const string T_COURS_INCONNU = "COURS_INCONNU";
    private const string T_INSCRIPTION_SANS_COURS = "INSCRIPTION_SANS_COURS";
    private const string T_DUPLICATA_NOTE = "DUPLICATA_NOTE";
    private const string T_NOTE_SANS_CREDIT = "NOTE_SANS_CREDIT";

    public AnomalyService(IDataSource ds) => _ds = ds;

    /// <summary>
    /// Retourne la liste des anomalies détectées (filtrable par matricule).
    /// </summary>
    public async Task<IReadOnlyList<Anomaly>> BuildAsync(string? onlyMatricule, CancellationToken ct)
    {
        var anomalies = new List<Anomaly>(128);

        // Récupération des données.
        var inscriptions = await _ds.InscriptionsAsync(onlyMatricule, ct);
        var notes = await _ds.NotesAsync(onlyMatricule, null, ct);
        var cours = await _ds.CoursAsync(null, ct);

        var coursBy = cours.ToFrozenDictionary(c => c.mnemonique, c => c, StringComparer.OrdinalIgnoreCase);

        // On garde une inscription par (matricule, année) (si doublons : on prend la première).
        var inscByKey = inscriptions
            .GroupBy(i => (i.matricule, i.annee))
            .ToDictionary(g => g.Key, g => g.First());

        // 1) Inscription sans liste de cours.
        foreach (var kv in inscByKey)
        {
            var i = kv.Value;
            if (i.cours_json == null || i.cours_json.Length == 0)
                anomalies.Add(new Anomaly { type = T_INSCRIPTION_SANS_COURS, matricule = i.matricule, annee = i.annee, detail = "cours_json vide" });
        }

        // 2) Cours suivi dont le code est inconnu dans le référentiel des cours.
        foreach (var kv in inscByKey)
        {
            var i = kv.Value;
            var arr = i.cours_json ?? Array.Empty<string>();
            for (var k = 0; k < arr.Length; k++)
            {
                var code = arr[k];
                if (!coursBy.ContainsKey(code))
                    anomalies.Add(new Anomaly { type = T_COURS_INCONNU, matricule = i.matricule, annee = i.annee, detail = $"mnemonique inconnu: {code}" });
            }
        }

        // Prépare un set des cours auxquels chaque étudiant est inscrit.
        var enrolled = new Dictionary<string, HashSet<string>>(StringComparer.OrdinalIgnoreCase);
        foreach (var kv in inscByKey)
        {
            var i = kv.Value;
            if (!enrolled.TryGetValue(i.matricule, out var set))
            {
                set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                enrolled[i.matricule] = set;
            }
            var arr = i.cours_json ?? Array.Empty<string>();
            for (var k = 0; k < arr.Length; k++) set.Add(arr[k]);
        }

        // 3) Doublons de notes (même étudiant, même cours).
        var dups = notes
            .GroupBy(n => (n.matricule.ToLowerInvariant(), n.mnemonique.ToLowerInvariant()))
            .Where(g => g.Count() > 1)
            .ToArray();
        for (var i = 0; i < dups.Length; i++)
        {
            var g = dups[i];
            anomalies.Add(new Anomaly
            {
                type = T_DUPLICATA_NOTE,
                matricule = g.Key.Item1,
                annee = FindYearOrZero(g.Key.Item1, inscByKey),
                detail = $"doublons pour {g.Key.Item2} (count={g.Count()})"
            });
        }

        // 4) Note sans inscription correspondante.
        for (var idx = 0; idx < notes.Count; idx++)
        {
            var n = notes[idx];
            if (!enrolled.TryGetValue(n.matricule, out var set) || !set.Contains(n.mnemonique))
                anomalies.Add(new Anomaly
                {
                    type = T_NOTE_SANS_INSCRIPTION,
                    matricule = n.matricule,
                    annee = FindYearOrZero(n.matricule, inscByKey),
                    detail = $"note trouvée sans inscription pour {n.mnemonique}"
                });
        }

        // 5) Note associée à un cours dont le crédit <= 0.
        for (var i = 0; i < notes.Count; i++)
        {
            var n = notes[i];
            if (coursBy.TryGetValue(n.mnemonique, out var c) && c.credit <= 0)
                anomalies.Add(new Anomaly
                {
                    type = T_NOTE_SANS_CREDIT,
                    matricule = n.matricule,
                    annee = FindYearOrZero(n.matricule, inscByKey),
                    detail = $"crédit <= 0 pour {n.mnemonique}"
                });
        }

        return anomalies;
    }

    /// <summary>
    /// Retrouve une année associée au matricule (sinon 0).
    /// Sert à contextualiser l'anomalie quand l'année n'est pas évidente.
    /// </summary>
    private static int FindYearOrZero(string matricule, IReadOnlyDictionary<(string matricule, int annee), Inscription> inscByKey)
    {
        foreach (var kv in inscByKey)
            if (string.Equals(kv.Key.matricule, matricule, StringComparison.OrdinalIgnoreCase))
                return kv.Key.annee;
        return 0;
    }
}
