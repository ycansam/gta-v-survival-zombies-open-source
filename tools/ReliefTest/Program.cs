using System;
using System.IO;
using UltimoRefugio.Infected;

var path = Path.Combine(Path.GetTempPath(), "ReliefTest-" + Guid.NewGuid().ToString("N"), "muertes.txt");
var now = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
int failed = 0;
void Check(bool ok, string what) { if (!ok) { failed++; Console.WriteLine("FALLA: " + what); } }
DeathRelief Make() => new DeathRelief(path, _ => { }, () => now);

var relief = Make();
relief.Record(0, 0);
Check(relief.Factor(0, 0) == 1f, "1 muerte sin ayuda");
relief.Record(100, 0);
Check(relief.Factor(50, 0) == 0.65f, "2 muertes");
Check(Make().Factor(50, 0) == 0.65f, "sobrevive a la recarga");
Check(relief.Factor(2000, 0) == 1f, "lejos sin ayuda");
relief.Record(50, 0);
relief.Record(50, 0);
Check(relief.Factor(50, 0) == 0.40f, "tope con 3 o más");
Check(relief.Scale(10, 50, 0) == 4, "10 -> 4");
relief.Update(3000, 0, "a");
Check(relief.Factor(50, 0) == 0.40f, "reaparecer lejos no olvida");
relief.Update(50, 0, "a");
relief.Update(700, 0, "a");
Check(relief.Factor(50, 0) == 1f, "alejarse olvida");
relief.Record(0, 0);
relief.Record(0, 0);
now = now.AddMinutes(19);
Check(relief.Factor(0, 0) == 1f, "caduca con el tiempo");
relief.Record(0, 0);
relief.Record(0, 0);
relief.Update(0, 0, "b");
Check(relief.Factor(0, 0) == 1f, "objetivo completado olvida");
Directory.Delete(Path.GetDirectoryName(path), true);
Console.WriteLine(failed == 0 ? "OK" : failed + " fallos");
return failed;
