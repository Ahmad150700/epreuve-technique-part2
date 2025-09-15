using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using EpreuveTechnique_Part2.Models;

namespace EpreuveTechnique_Part2.Utils;

/// <summary>
/// Utilitaire pour écrire un export CSV de bulletins.
/// </summary>
public static class CsvWriter
{
    // Options de sérialisation JSON pour la colonne "details" .
    private static readonly JsonSerializerOptions JsonOpts = new()
    {
        PropertyNamingPolicy = null,
        WriteIndented = false,
        // Autorise les caractères non échappés (utile pour écrire du JSON "lisible" dans une colonne CSV).
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    /// <summary>
    /// Ecrit le CSV des bulletins dans le writer fourni.
    /// </summary>
    public static async Task WriteBulletinsCsvAsync(TextWriter writer, IReadOnlyList<Bulletin> items, CancellationToken ct)
    {
        // En-tête : séparateur ; (compatible Excel quand "sep=;" a été écrit avant)
        await writer.WriteLineAsync("matricule;nom;prenom;annee;ects_total_inscrits;ects_obtenus;moyenne_ponderee;reussite;details");

        for (var i = 0; i < items.Count; i++)
        {
            ct.ThrowIfCancellationRequested();
            var b = items[i];

            // Pour "details", on ordonne les cours par code puis on sérialise en JSON compact.
            var ordered = b.details.OrderBy(d => d.mnemonique, StringComparer.OrdinalIgnoreCase).ToArray();
            var detailsJson = JsonSerializer.Serialize(ordered, JsonOpts);

            // Chaque valeur est écrite séparée par un ';' (en remplaçant ';' dans le texte par ',').
            await writer.WriteAsync(b.matricule); await writer.WriteAsync(';');
            await writer.WriteAsync(Escape(b.nom)); await writer.WriteAsync(';');
            await writer.WriteAsync(Escape(b.prenom)); await writer.WriteAsync(';');
            await writer.WriteAsync(b.annee.ToString()); await writer.WriteAsync(';');
            await writer.WriteAsync(b.ects_total_inscrits.ToString()); await writer.WriteAsync(';');
            await writer.WriteAsync(b.ects_obtenus.ToString()); await writer.WriteAsync(';');
            await writer.WriteAsync(b.moyenne_ponderee.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture)); await writer.WriteAsync(';');
            await writer.WriteAsync(b.reussite ? "true" : "false"); await writer.WriteAsync(';');
            await writer.WriteLineAsync(Escape(detailsJson));
        }
    }

    /// <summary>
    /// Petits nettoyages pour éviter de "casser" le CSV : remplace ';' par ',' et supprime les sauts de ligne.
    /// </summary>
    private static string Escape(string s)
    {
        if (string.IsNullOrEmpty(s)) return string.Empty;
        var t = s.Replace(';', ',');
        t = t.Replace("\r", " ").Replace("\n", " ");
        return t;
    }
}
