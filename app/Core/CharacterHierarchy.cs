namespace CheatGuys.Script.Core;
public sealed record CharacterType(int Order,string Name);
public static class CharacterHierarchy
{
    public static string Label(Character c)=>c.ProfileFields.TryGetValue("hierarchy",out var custom)?custom:CharacterDossier.Attribute(c,"Jerarquía");
    public static bool HasDossier(Character character)=>!DialoguePresentation.HasIncidentalId(character.Id)&&
        !Label(character).TrimStart().StartsWith("Incidental",StringComparison.OrdinalIgnoreCase);
    public static CharacterType Type(Character c)
    {
        var text=Label(c).Trim();
        if(text.StartsWith("Protagon",StringComparison.OrdinalIgnoreCase))return new(0,"Protagonistas");
        if(text.StartsWith("Principal",StringComparison.OrdinalIgnoreCase))return new(1,"Principales");
        if(text.StartsWith("Secundari",StringComparison.OrdinalIgnoreCase))return new(2,"Secundarios");
        if(text.StartsWith("Antagon",StringComparison.OrdinalIgnoreCase))return new(3,"Antagonistas");
        if(text.StartsWith("Recurrent",StringComparison.OrdinalIgnoreCase))return new(4,"Recurrentes");
        if(text.StartsWith("Terciari",StringComparison.OrdinalIgnoreCase))return new(5,"Terciarios");
        if(text.StartsWith("Incidental",StringComparison.OrdinalIgnoreCase))return new(6,"Incidentales");
        return new(7,"Sin clasificar");
    }
    public static List<Character> Sort(IEnumerable<Character> characters)=>characters.OrderBy(c=>Type(c).Order).ThenBy(c=>c.FullName,StringComparer.Create(System.Globalization.CultureInfo.GetCultureInfo("es-MX"),true)).ToList();
}
