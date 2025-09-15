namespace EpreuveTechnique_Part2.Models.Dto;

public sealed class InscriptionDto
{
    public string? matricule { get; set; }
    public string? nom { get; set; }
    public string? prenom { get; set; }
    public int annee_etude { get; set; }   
    public string? cours_json { get; set; }   
}
