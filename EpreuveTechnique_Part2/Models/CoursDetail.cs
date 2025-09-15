namespace EpreuveTechnique_Part2.Models;

public class CoursDetail
{
    public string mnemonique { get; set; } = string.Empty;
    public string intitule { get; set; } = string.Empty;
    public int credit { get; set; }
    public string titulaire { get; set; } = string.Empty;
    public int? note { get; set; }
}
