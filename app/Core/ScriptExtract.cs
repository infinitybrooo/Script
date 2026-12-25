namespace CheatGuys.Script.Core;

/// <summary>Null en Scenes o CharacterIds significa todo. El identificador "" representa los parlamentos sin asignar.</summary>
public sealed record ExtractOptions
{
    public IReadOnlySet<int>? Scenes { get; init; }
    public IReadOnlySet<string>? CharacterIds { get; init; }
    public bool Headings { get; init; } = true;
    public bool Parentheticals { get; init; } = true;
    public bool Actions { get; init; }
    public bool PreviousCue { get; init; }
}

public static class ScriptExtract
{
    /// <summary>Copia reducida con identidad nueva; nunca modifica el origen. Actions y PreviousCue solo aplican con CharacterIds.</summary>
    public static ScriptProject Apply(ScriptProject project, IEnumerable<Character> cast, ExtractOptions options) => throw new NotImplementedException();
    /// <summary>Parlamentos (todas las modalidades) que incluirá el extracto; el pie no cuenta.</summary>
    public static int CountSpeeches(ScriptProject project, ExtractOptions options) => throw new NotImplementedException();
    /// <summary>CSV con BOM: Escena, Encabezado, Personaje, Modalidad, Acotacion, Texto.</summary>
    public static byte[] LinesCsv(ScriptProject extract, IEnumerable<Character> cast) => throw new NotImplementedException();
}
