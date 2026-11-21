namespace CheatGuys.Script.Core;
public static class SelectiveResolution
{
 // Choices are explicit for every difference. Structure remains an indivisible
 // choice, so a block is never silently detached from its scene.
 public static ScriptProject Build(ScriptProject local,Dictionary<string,string> remote,SyncReview review,IReadOnlyDictionary<string,bool> useLocal)
 {
  if(!review.IsCurrent(local,remote))throw new IOException("Las versiones cambiaron; vuelve a comparar.");
  if(review.Differences.Any(d=>!useLocal.ContainsKey(d.Key))||useLocal.Keys.Any(k=>!review.Differences.Any(d=>d.Key==k)))throw new IOException("Elige una versión para cada diferencia.");
  var current=SharedScript.Elements(local,remote.ContainsKey("characters"));var shared=SharedScript.Elements(SharedScript.Apply(local,remote),remote.ContainsKey("characters"));var merged=new Dictionary<string,string>(shared);
  foreach(var diff in review.Differences){var source=useLocal[diff.Key]?current:shared;if(source.TryGetValue(diff.Key,out var value))merged[diff.Key]=value;else merged.Remove(diff.Key);}
  ScriptProject result;try{result=SharedScript.Apply(local,merged);}catch(Exception ex)when(ex is KeyNotFoundException or System.Text.Json.JsonException or InvalidDataException or InvalidOperationException){throw new IOException("La selección combina una estructura con bloques incompatibles. Revisa la estructura y las escenas añadidas o eliminadas.",ex);}
  var active=SharedScript.Elements(result,merged.ContainsKey("characters"));
  foreach(var diff in review.Differences)if((useLocal[diff.Key]?current:shared).ContainsKey(diff.Key)&&!active.ContainsKey(diff.Key))throw new IOException("Un bloque elegido queda fuera de la estructura seleccionada. Revisa ambas elecciones.");
  return result;
 }
}
