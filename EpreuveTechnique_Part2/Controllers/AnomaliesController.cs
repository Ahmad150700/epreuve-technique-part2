using EpreuveTechnique_Part2.Services;
using Microsoft.AspNetCore.Mvc;

namespace EpreuveTechnique_Part2.Controllers;

[ApiController]
[Route(RouteBase)]
public sealed class AnomaliesController : ControllerBase
{
    private const string RouteBase = "api/v1/anomalies";
    private readonly AnomalyService _svc;
    public AnomaliesController(AnomalyService svc) => _svc = svc;

    /// <summary>
    /// GET /api/v1/anomalies?matricule=...
    /// Retourne la liste des anomalies au format JSON (200 OK).
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> Get([FromQuery] string? matricule, CancellationToken ct = default)
    {
        var data = await _svc.BuildAsync(matricule, ct);
        return Ok(data); // sérialisation JSON via ASP.NET Core
    }
}
