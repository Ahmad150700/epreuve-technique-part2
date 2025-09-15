using EpreuveTechnique_Part2.Models;

namespace EpreuveTechnique_Part2.Interfaces;

/// <summary>
/// Abstraction de la source de données (implémentée par RemoteApi).
/// Permet d'injecter facilement une autre source lors des tests.
/// </summary>
public interface IDataSource
{
    Task<IReadOnlyList<Inscription>> InscriptionsAsync(string? matricule, CancellationToken ct);
    Task<IReadOnlyList<Note>> NotesAsync(string? matricule, string? mnemonique, CancellationToken ct);
    Task<IReadOnlyList<Cours>> CoursAsync(string? mnemonique, CancellationToken ct);
}
