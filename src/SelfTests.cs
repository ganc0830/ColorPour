using System.IO;
using System.Text.Json;
namespace ColorPour;
public static class SelfTests
{
 public static string Run()
 {
  var results=new List<string>();void Check(bool ok,string name){if(!ok)throw new Exception(name);results.Add("PASS "+name);}
  int[][] sample=[[0,1,1],[1,1],[],[0,0,0]];
  Check(Engine.Amount(sample,0,1)==2,"continuous top layers pour together");
  Check(Engine.Amount(sample,0,3)==0&&Engine.Amount(sample,2,0)==0&&Engine.Amount(sample,0,0)==0,"reject wrong color / empty source / self");
  var p=Engine.Pour(sample,0,1)!;Check(p[0].SequenceEqual(new[]{0})&&p[1].Length==4&&sample[0].Length==3,"pour preserves original board");
  Check(Engine.Amount([[0,1,1],[1,1,1]],0,1)==1,"capacity caps pour amount");
  Check(!Engine.Won([[0,0],[0,0],[]])&&Engine.Won([[0,0,0,0],[]]),"win requires full single-color bottles");
  Check(Level.All.Length==30 && Level.All.Select(l=>Engine.Key(l.Bottles)).Distinct().Count()==30,"30 unique levels");
  foreach(var l in Level.All)
  {
   Check(Engine.Valid(l.Bottles,l.Colors)&&!Engine.Won(l.Bottles),$"level {l.Id} structure");
   var b=Engine.Copy(l.Bottles);foreach(var m in l.Solution){b=Engine.Pour(b,m.From,m.To)??throw new Exception($"illegal stored solution {l.Id}");if(!Engine.Valid(b,l.Colors))throw new Exception("conservation");}
   Check(Engine.Won(b),$"level {l.Id} reference solution");
   var solved=Engine.Solve(l.Bottles)??throw new Exception($"solver timeout {l.Id}");b=Engine.Copy(l.Bottles);foreach(var m in solved)b=Engine.Pour(b,m.From,m.To)??throw new Exception("illegal solver move");Check(Engine.Won(b),$"level {l.Id} live hint solver");
  }
  var g=new Game();var initial=JsonSerializer.Serialize(g.Data.Board);var first=Level.All[0].Solution[0];g.Pour(first.From,first.To);g.Undo();Check(g.Data.Moves==0&&JsonSerializer.Serialize(g.Data.Board)==initial,"undo exactly restores board and count");
  foreach(var m in Level.All[0].Solution)g.Pour(m.From,m.To);Check(g.Data.Best[1]==Level.All[0].Solution.Length,"completion records personal best");g.Select(2);Check(g.Data.Moves==0&&g.Data.Undo.Count==0&&g.Data.Best.ContainsKey(1),"switch resets run but retains records");
  var rng=new Random(42);int moves=0;for(int i=0;i<100;i++){g.Select(1+rng.Next(30));for(int j=0;j<60;j++){var options=Engine.Moves(g.Data.Board).ToArray();if(options.Length==0)break;var m=options[rng.Next(options.Length)];var before=JsonSerializer.Serialize(g.Data.Board);if(!g.Pour(m.From,m.To))break;if(!Engine.Valid(g.Data.Board,g.Level.Colors))throw new Exception("random conservation");g.Undo();if(JsonSerializer.Serialize(g.Data.Board)!=before)throw new Exception("random undo");g.Pour(m.From,m.To);moves++;}}
  Check(moves>100,"100 random games: conservation and undo invariants");
  string? old=Environment.GetEnvironmentVariable("COLORPOUR_DATA");string dir=Path.Combine(Path.Combine(Path.GetTempPath(),"ColorPour-tests"),"tests-"+Guid.NewGuid().ToString("N"));Environment.SetEnvironmentVariable("COLORPOUR_DATA",dir);
  try{g.Select(3);var m=Level.All[2].Solution[0];g.Pour(m.From,m.To);Store.Save(g.Data);var restored=Store.Load();Check(restored.LevelId==3&&restored.Moves==1&&restored.Undo.Count==1,"save and restart roundtrip");Store.Save(g.Data);File.WriteAllText(Store.FilePath,"broken");restored=Store.Load();Check(restored.Moves==1&&Store.Notice.Contains("备份"),"corrupt primary recovers from backup");File.WriteAllText(Store.FilePath+".bak","{}");Check(Store.Load().LevelId==1,"invalid backups recover fresh");}
  finally{Environment.SetEnvironmentVariable("COLORPOUR_DATA",old);}
  Check(!Engine.Valid([[0,0,0,0],[],[],[],[]],3),"reject incomplete color counts");
  return string.Join(Environment.NewLine,results)+$"\nTOTAL {results.Count} PASS; randomized legal moves {moves}\n";
 }
}
