namespace EpreuveTechnique_Part2.Http;

/// <summary>
/// Options de configuration pour l'API distante (appsettings.json → "RemoteApi").
/// </summary>
public sealed class RemoteApiOptions
{
    /// <summary>
    /// URL de base de l'API distante (sans slash final).
    /// </summary>
    public string BaseUrl { get; set; } = "";
}
