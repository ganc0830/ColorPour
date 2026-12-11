using System.IO;
using System.Reflection;
using System.Text.Json;
namespace ColorPour;

public record Move(int From, int To);
public sealed class Level
{
 public int Id {get;set;} public int Colors {get;set;} public int[][] Bottles {get;set;}=[]; public Move[] Solution {get;set;}=[];
 public static readonly Level[] All=JsonSerializer.Deserialize<Level[]>(new StreamReader(Assembly.GetExecutingAssembly().GetManifestResourceStream("ColorPour.levels.json")!).ReadToEnd())!;
}
public static class Engine
{
 public static int[][] Copy(int[][] b)=>b.Select(x=>x.ToArray()).ToArray();
 public static bool Won(int[][] b)=>b.All(t=>t.Length==0 || t.Length==4 && t.All(c=>c==t[0]));
 public static bool Valid(int[][]? b,int colors)=>b!=null && b.Length==colors+2 && b.All(t=>t!=null && t.Length<=4 && t.All(c=>c>=0 && c<colors)) && Enumerable.Range(0,colors).All(c=>b.Sum(t=>t.Count(v=>v==c))==4);
 public static int Amount(int[][] b,int i,int j)
 {
  if(i<0||j<0||i>=b.Length||j>=b.Length||i==j||b[i].Length==0||b[j].Length==4)return 0;
  var a=b[i];var d=b[j];if(d.Length>0 && d[^1]!=a[^1])return 0;
  int n=1;while(n<a.Length && a[^(n+1)]==a[^1])n++;return Math.Min(n,4-d.Length);
 }
 public static int[][]? Pour(int[][] b,int i,int j)
 {
  int n=Amount(b,i,j);if(n==0)return null;var c=Copy(b);c[j]=[..b[j],..b[i][^n..]];c[i]=b[i][..^n];return c;
 }
 public static string Key(int[][] b)=>string.Join("|",b.Select(t=>string.Concat(t.Select(c=>(char)('A'+c)))).Order(StringComparer.Ordinal));
 public static IEnumerable<Move> Moves(int[][] b)
 {
  for(int i=0;i<b.Length;i++)
  {
   if(b[i].Length==0)continue; bool empty=false;
   for(int j=0;j<b.Length;j++)
   {
    if(Amount(b,i,j)==0)continue;
    if(b[j].Length==0){if(empty || b[i].All(c=>c==b[i][0]))continue;empty=true;}
    yield return new(i,j);
   }
  }
 }
 public static Move[]? Solve(int[][] board,int limit=120000)
 {
  var seen=new HashSet<string>();var path=new List<Move>();var clock=System.Diagnostics.Stopwatch.StartNew();
  bool Visit(int[][] b)
  {
   if(Won(b))return true;
   if(path.Count>=120 || seen.Count>=limit || clock.ElapsedMilliseconds>3500 || !seen.Add(Key(b)))return false;
   foreach(var m in Moves(b).OrderByDescending(m=>b[m.To].Length))
   {path.Add(m);if(Visit(Pour(b,m.From,m.To)!))return true;path.RemoveAt(path.Count-1);}
   return false;
  }
  return Visit(Copy(board))?path.ToArray():null;
 }
}
public sealed class SaveData
{
 public int Version {get;set;}=1;public int LevelId {get;set;}=1;public int[][] Board {get;set;}=Engine.Copy(Level.All[0].Bottles);
 public List<int[][]> Undo {get;set;}=[];public int Moves {get;set;} public int Hints {get;set;}
 public Dictionary<int,int> Best {get;set;}=[];
}
public sealed class Game
{
 public SaveData Data {get;private set;} public Level Level=>Level.All[Data.LevelId-1];
 public Game(SaveData? data=null){Data=data??new();}
 public bool Pour(int i,int j)
 {
  if(Engine.Won(Data.Board))return false;var b=Engine.Pour(Data.Board,i,j);if(b==null)return false;
  Data.Undo.Add(Engine.Copy(Data.Board));if(Data.Undo.Count>100)Data.Undo.RemoveAt(0);
  Data.Board=b;Data.Moves++;
  if(Engine.Won(b) && (!Data.Best.TryGetValue(Data.LevelId,out int best)||Data.Moves<best))Data.Best[Data.LevelId]=Data.Moves;
  return true;
 }
 public bool Undo(){if(Data.Undo.Count==0)return false;Data.Board=Data.Undo[^1];Data.Undo.RemoveAt(Data.Undo.Count-1);Data.Moves=Math.Max(0,Data.Moves-1);return true;}
 public void Select(int id){if(id<1||id>Level.All.Length)throw new ArgumentOutOfRangeException(nameof(id));Data.LevelId=id;Data.Board=Engine.Copy(Level.Bottles);Data.Moves=0;Data.Hints=0;Data.Undo.Clear();}
}
public static class Store
{
 public static string Root=>Environment.GetEnvironmentVariable("COLORPOUR_DATA")??Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"ColorPour","data");
 public static string FilePath=>Path.Combine(Root,"state.json");
 public static string Notice {get;private set;}="";
 static bool Valid(SaveData s)=>s.Version==1 && s.LevelId>=1 && s.LevelId<=30 && Engine.Valid(s.Board,Level.All[s.LevelId-1].Colors) && s.Moves>=0 && s.Hints>=0 && s.Undo!=null && s.Undo.Count<=100 && s.Undo.Count<=s.Moves && s.Undo.All(b=>Engine.Valid(b,Level.All[s.LevelId-1].Colors)) && s.Best!=null && s.Best.All(kv=>kv.Key>=1 && kv.Key<=30 && kv.Value>0);
 public static SaveData Load()
 {
  Notice="";foreach(var path in new[]{FilePath,FilePath+".bak"})
  {
   if(!File.Exists(path))continue;
   try{var s=JsonSerializer.Deserialize<SaveData>(File.ReadAllText(path));if(s==null||!Valid(s))throw new InvalidDataException();if(path.EndsWith(".bak"))Notice="已从备份恢复进度。";return s;}
   catch(Exception ex) when(ex is IOException or JsonException or InvalidDataException or UnauthorizedAccessException){Notice="存档无法读取，已开始新游戏；原文件保留在数据目录。";}
  }
  return new();
 }
 public static void Save(SaveData s)
 {
  if(!Valid(s))throw new InvalidDataException("进度校验失败");Directory.CreateDirectory(Root);
  string temp=FilePath+".tmp";File.WriteAllText(temp,JsonSerializer.Serialize(s));
  if(File.Exists(FilePath))File.Replace(temp,FilePath,FilePath+".bak",true);else File.Move(temp,FilePath);
 }
}
