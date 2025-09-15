using System.Collections.Frozen;
using EpreuveTechnique_Part2.Interfaces;
using EpreuveTechnique_Part2.Models;

namespace EpreuveTechnique_Part2.Services;

/// <summary>
/// Service métier : construit des bulletins à partir des inscriptions, notes et cours.
/// </summary>
public class BulletinService
{
    private readonly IDataSource _ds;
    public BulletinService(IDataSource ds) => _ds = ds;

    /// <summary>
    /// Construit la liste des bulletins (filtrable par matricule).
    /// </summary>
    public async Task<IReadOnlyList<Bulletin>> BuildAsync(string? onlyMatricule, CancellationToken ct)
    {
        // Chargements des données depuis la source (API distante via RemoteApi).
        var inscriptions = await _ds.InscriptionsAsync(onlyMatricule, ct);
        var notes = await _ds.NotesAsync(onlyMatricule, null, ct);
        var cours = await _ds.CoursAsync(null, ct);

        // Indexation des cours par mnemonique pour accès rapide.
        var coursBy = cours.ToFrozenDictionary(c => c.mnemonique, c => c, StringComparer.OrdinalIgnoreCase);

        // Regroupement des inscriptions par (matricule, année).
        var groups = inscriptions
            .GroupBy(i => new { i.matricule, i.annee })
            .Select(g => g.ToArray())
            .ToArray();

        var result = new List<Bulletin>(groups.Length);

        for (var gi = 0; gi < groups.Length; gi++)
        {
            var arr = groups[gi];
            var head = arr[0]; // même étudiant/année → on prend le premier comme "tête"
            var followed = head.cours_json ?? Array.Empty<string>();

            // Construit la liste des détails, en mettant 0 lorsque la note manque.
            var details = BuildDetailsWithZeroForMissingNotes(followed, notes, head.matricule, coursBy);

            // Calcul des agrégats ECTS et de la moyenne pondérée.
            var ectsTotal = 0; var ectsOk = 0; var sumW = 0; var sumCred = 0;
            for (var i = 0; i < details.Count; i++)
            {
                var d = details[i];
                ectsTotal += d.credit;

                var n = d.note ?? 0;
                if (n >= 10) ectsOk += d.credit;

                sumW += n * d.credit;
                sumCred += d.credit;
            }

            var avg = sumCred > 0 ? (double)sumW / sumCred : 0d;
            // Règle de réussite : au moins 60 ECTS obtenus OU moyenne >= 10.
            var success = ectsOk >= 60 || avg >= 10.0;

            result.Add(new Bulletin
            {
                matricule = head.matricule,
                nom = head.nom,
                prenom = head.prenom,
                annee = head.annee,
                ects_total_inscrits = ectsTotal,
                ects_obtenus = ectsOk,
                moyenne_ponderee = Math.Round(avg, 2, MidpointRounding.AwayFromZero),
                // On trie les détails par mnemonique pour stabilité d'affichage/export.
                reussite = success,
                details = details.OrderBy(d => d.mnemonique, StringComparer.OrdinalIgnoreCase).ToArray()
            });
        }

        return result;
    }

    /// <summary>
    /// Pour chaque code suivi, produit un CoursDetail :
    /// - si le cours existe : reprend intitule/credit/titulaire, et associe la note trouvée (ou 0 si manquante)
    /// - si le cours est inconnu : met des valeurs par défaut et note = null
    /// </summary>
    private static List<CoursDetail> BuildDetailsWithZeroForMissingNotes(
        IReadOnlyList<string> followedCodes,
        IReadOnlyList<Note> notes,
        string matricule,
        IReadOnlyDictionary<string, Cours> coursBy)
    {
        var details = new List<CoursDetail>(followedCodes.Count);

        // Index des notes par mnemonique pour l'étudiant donné (on conserve une seule note par code).
        var notesByCode = notes
            .Where(n => n.matricule == matricule)
            .GroupBy(n => n.mnemonique, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => g.First(), StringComparer.OrdinalIgnoreCase);

        for (var i = 0; i < followedCodes.Count; i++)
        {
            var code = followedCodes[i];

            // Cours inconnu côté référentiel : on marque "(inconnu)" et pas de note (null).
            if (!coursBy.TryGetValue(code, out var c))
            {
                details.Add(new CoursDetail
                {
                    mnemonique = code,
                    intitule = "(inconnu)",
                    credit = 0,
                    titulaire = "",
                    note = null
                });
                continue;
            }

            // Si note absente → 0 (convention métier pour le calcul).
            int? n = notesByCode.TryGetValue(code, out var found) ? found.note : 0;

            details.Add(new CoursDetail
            {
                mnemonique = c.mnemonique,
                intitule = c.intitule,
                credit = Math.Max(c.credit, 0),
                titulaire = c.titulaire,
                note = n
            });
        }

        return details;
    }
}
