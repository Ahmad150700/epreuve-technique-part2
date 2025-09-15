using System.Text;
using EpreuveTechnique_Part2.Services;
using EpreuveTechnique_Part2.Utils;
using Microsoft.AspNetCore.Mvc;

namespace EpreuveTechnique_Part2.Controllers;

[ApiController]
[Route(RouteBase)]
public sealed class BulletinsController : ControllerBase
{
    private const string RouteBase = "api/v1/bulletins";
    private readonly BulletinService _svc;
    public BulletinsController(BulletinService svc) => _svc = svc;

    /// <summary>
    /// GET /api/v1/bulletins?matricule=...
    /// Retourne un fichier CSV (avec BOM UTF-8 et "sep=;") téléchargeable.
    /// </summary>
    [HttpGet]
    public async Task Get([FromQuery] string? matricule, CancellationToken ct = default)
    {
        // Déclare la réponse comme CSV + forcer le téléchargement avec un nom de fichier.
        Response.ContentType = "text/csv; charset=utf-8";
        Response.Headers.ContentDisposition = "attachment; filename=bulletins.csv";

        // Encodage UTF-8 avec BOM pour une meilleure compatibilité Excel.
        var utf8WithBom = new UTF8Encoding(encoderShouldEmitUTF8Identifier: true);
        await using var writer = new StreamWriter(Response.Body, utf8WithBom, leaveOpen: true);

        // Indication du séparateur pour Excel.
        await writer.WriteLineAsync("sep=;");

        // Construction des données et écriture en CSV.
        var data = await _svc.BuildAsync(matricule, ct);
        await CsvWriter.WriteBulletinsCsvAsync(writer, data, ct);
        await writer.FlushAsync();
    }
}
