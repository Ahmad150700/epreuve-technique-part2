namespace EpreuveTechnique_Part2.Models;

public class Anomaly
{
    public string type { get; set; } = string.Empty;
    public string matricule { get; set; } = string.Empty;
    public int annee { get; set; }
    public string detail { get; set; } = string.Empty;
}
