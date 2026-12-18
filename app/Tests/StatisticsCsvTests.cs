using System.Text;
using CheatGuys.Script.Core;

static class StatisticsCsvTests
{
    public static void Run(Action<bool,string> check)
    {
        const string header = "\uFEFFGuion,Revision,Personaje,ParlamentosHablados,Palabras,EscenasConVoz,PensamientosAudibles,Cantos,Mensajes\r\n";
        var doc = ProductionTests.Sample();
        doc.Title = "=Guion, \"ñ\"\n🎙️";
        doc.Revision = 17;
        foreach (var prefix in "=+-@\t\r")
        {
            var actor = new Character { Id = "a", Name = prefix + "Ana" };
            var expected = header + $"\"'=Guion, \"\"ñ\"\"\n🎙️\",17,\"'{prefix}Ana\",4,8,2,1,1,1\r\n";
            check(StatisticsCsv.Write(doc, [actor]).SequenceEqual(Encoding.UTF8.GetBytes(expected)),
                $"CSV WPF de nueve columnas, prefijo U+{(int)prefix:X4}");
        }
        check(StatisticsCsv.Write(new(), []).SequenceEqual(Encoding.UTF8.GetBytes(header)), "CSV vacío con BOM único");
        doc.Title = "Ensayo";
        doc.Scenes[1].Blocks.Add(new() { Kind = BlockKind.Dialogue, Text = "Hola", CharacterId = "b" });
        var two = header + "\"Ensayo\",17,\"Ana\",4,8,2,1,1,1\r\n\"Ensayo\",17,\"Beto\",1,1,1,0,0,0\r\n";
        check(StatisticsCsv.Write(doc, [new() { Id="a", Name="Ana" }, new() { Id="b", Name="Beto" }])
            .SequenceEqual(Encoding.UTF8.GetBytes(two)), "CSV WPF con CRLF entre filas");
    }
}
