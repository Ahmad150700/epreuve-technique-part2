namespace EpreuveTechnique_Part2.Models;

public class Bulletin
{
    public string matricule { get; set; } = string.Empty;
    public string nom { get; set; } = string.Empty;
    public string prenom { get; set; } = string.Empty;
    public int annee { get; set; }

    public int ects_total_inscrits { get; set; }
    public int ects_obtenus { get; set; }
    public double moyenne_ponderee { get; set; }
    public bool reussite { get; set; }

    public IReadOnlyList<CoursDetail> details { get; set; } = Array.Empty<CoursDetail>();
}
