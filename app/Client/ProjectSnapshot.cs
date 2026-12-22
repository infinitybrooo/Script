using System.Reflection;
using CheatGuys.Script.Core;
namespace InfinityScript.Client;

// Copia aislada del guion sin serializarlo: comparte cadenas y valores inmutables y
// duplica cada objeto, lista o diccionario que una edición posterior pueda modificar.
// MemberwiseClone conserva también las propiedades simples que se añadan al modelo;
// una referencia mutable nueva debe copiarse aquí (lo comprueba Client.Tests).
static class ProjectSnapshot
{
 static readonly Func<object,object> shallow=typeof(object).GetMethod("MemberwiseClone",BindingFlags.Instance|BindingFlags.NonPublic)!.CreateDelegate<Func<object,object>>();
 static T Copy<T>(T value) where T:class=>(T)shallow(value);
 public static ScriptProject Of(ScriptProject source)
 {
  var project=Copy(source);
  if(source.Identity!=null)project.Identity=Copy(source.Identity);
  project.Scenes=source.Scenes.ConvertAll(Of);
  project.Characters=source.Characters.ConvertAll(Of);
  project.ImportWarnings=[..source.ImportWarnings];
  return project;
 }
 static Scene Of(Scene source){var scene=Copy(source);scene.Blocks=source.Blocks.ConvertAll(Of);return scene;}
 static ScriptBlock Of(ScriptBlock source){var block=Copy(source);if(source.SourceLines!=null)block.SourceLines=[..source.SourceLines];return block;}
 static Character Of(Character source)
 {
  var character=Copy(source);
  character.ProfileFields=new(source.ProfileFields,source.ProfileFields.Comparer);
  if(source.AdditionalFields!=null)character.AdditionalFields=new(source.AdditionalFields,source.AdditionalFields.Comparer);
  return character;
 }
}
