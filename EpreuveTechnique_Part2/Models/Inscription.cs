namespace EpreuveTechnique_Part2.Models;

public class Inscription
{
    public string matricule { get; set; } = string.Empty;
    public string nom { get; set; } = string.Empty;
    public string prenom { get; set; } = string.Empty;
    public int annee { get; set; }
    public string[] cours_json { get; set; } = Array.Empty<string>();
}
