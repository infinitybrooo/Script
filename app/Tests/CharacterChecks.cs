using CheatGuys.Script.Core;
static class CharacterChecks
{
    internal static void Run(Action<bool,string> check)
    {
        var c=new Character {Id="test",Name="ENSAYO",FullName="Personaje de ensayo",VoiceT1="Regla T1 literal.",BibleProfile="Identificación. Canon. Afiliación: Banda!. Edad de referencia: 15.\nFunción. Guitarrista.\nPersonalidad. Introvertida, atenta.\nLenguaje corporal. Manos cerca del cuerpo.\nForma de hablar y criterio vocal. Voz general sin atribución de temporada.\nRelaciones. Otro Personaje: Cooperan al ensayar.\nDato no clasificado. Este dato debe seguir disponible."};
        var source=c.BibleProfile;
        check(CharacterDossier.Field(c,"voice",1).Text=="Regla T1 literal.","ficha respeta voz específica T1");
        check(CharacterDossier.Field(c,"voice",2).Text=="Voz general sin atribución de temporada.","ficha distingue referencia general y etapa T1");
        check(CharacterDossier.Attribute(c,"Edad de referencia")=="15"&&CharacterDossier.Attribute(c,"Afiliación")=="Banda!","atributos conservan los rótulos documentados sin derivar una edad actual");
        c.ProfileFields["voice"]="Mi versión de trabajo.";
        check(CharacterDossier.Field(c,"voice",1).Text=="Mi versión de trabajo."&&c.VoiceT1=="Regla T1 literal."&&c.BibleProfile==source,"editar voz mantiene separada la fuente");
        check(CharacterDossier.Parse(source).ContainsKey("Dato no clasificado"),"apartados fuera de plantilla siguen accesibles en referencia completa");
        var other=new Character {Id="other",FullName="Otro Personaje",Name="OTRO"};check(CharacterDossier.Relations(c,[c,other]).Single().CharacterId=="other","relación usa identidad verificada del catálogo");
        var unknown=new Character {Id="unknown",Name="NUEVO",FullName="Nuevo personaje"};check(CharacterDossier.Field(unknown,"personality",1).Text=="","ficha sin fuente no inventa rasgos");
        var p=new ScriptProject {Characters=[c]};p.SchemaVersion=4;var loaded=ProjectCodec.Decode(ProjectCodec.Encode(p));check(loaded.SchemaVersion==5&&loaded.Characters[0].ProfileFields["voice"]=="Mi versión de trabajo.","proyecto antiguo migra conservando apartados editables");
        c.Favorite=true;check(ProjectCodec.Clone(p).Characters[0].Favorite,"favorito se conserva al guardar y reabrir");
        var lead=new Character {Id="lead",FullName="Z protagonista",BibleProfile="Identificación. Jerarquía: Protagonista."};var rival=new Character {Id="rival",FullName="A antagonista",Favorite=true,BibleProfile="Identificación. Jerarquía: Antagonista recurrente → rival / aliada."};var secondary=new Character {Id="secondary",FullName="Secundaria",BibleProfile="Identificación. Jerarquía: Secundaria futura."};
        var order=CharacterHierarchy.Sort([unknown,rival,secondary,lead]);check(order[0].Id=="lead"&&order[^1].Id=="unknown"&&CharacterHierarchy.Type(secondary).Name=="Secundarios","jerarquía agrupa variantes documentadas y mantiene sin clasificar los desconocidos");
        unknown.ProfileFields["hierarchy"]="Principal";check(CharacterHierarchy.Type(unknown).Name=="Principales"&&unknown.BibleProfile.Length==0,"tipo de trabajo cambia grupo sin inventar una referencia canónica");
        c.Notes="NOTA PRIVADA DE ENSAYO";p.Scenes[0].Blocks=[new ScriptBlock {Kind=BlockKind.Dialogue,CharacterId=c.Id,Text="Texto de ensayo."}];var md=MarkdownExport.Write(p,[c]);check(md.Contains("Mi versión de trabajo.")&&!md.Contains("NOTA PRIVADA DE ENSAYO"),"Markdown distingue criterio de trabajo y excluye notas personales");
        loaded.Characters[0].ProfileFields=null!;bool rejected=false;try{ProjectCodec.Decode(ProjectCodec.Encode(loaded));}catch(InvalidDataException){rejected=true;}check(rejected,"estructura inválida de ficha se rechaza antes de guardar");
    }
}
