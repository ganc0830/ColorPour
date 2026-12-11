using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
namespace ColorPour;
public partial class MainWindow : Window
{
 readonly Game game=new(Store.Load()); int selected=-1,revision; bool thinking;
 readonly string[] colors=["#D65264","#3683BF","#2E977C","#D3A139","#8B6EC2","#B36B3C"];
 readonly string[] names=["珊瑚红","湖蓝","松绿","金黄","紫罗兰","琥珀"];
 public MainWindow(){InitializeComponent();Render();if(Store.Notice!="")StatusText.Text=Store.Notice;}
 static SolidColorBrush Brush(string hex)=>(SolidColorBrush)new BrushConverter().ConvertFromString(hex)!;
 void Persist(){try{Store.Save(game.Data);}catch(Exception ex) when(ex is IOException or UnauthorizedAccessException){StatusText.Text="进度保存失败："+ex.Message;}}
 void Changed(){revision++;selected=-1;Render();Persist();}
 void Render()
 {
  var d=game.Data;bool won=Engine.Won(d.Board); LevelTitle.Text=$"第 {d.LevelId:00} 关";LevelDescription.Text=$"{game.Level.Colors} 种颜色 · 把每种颜色收集到同一个瓶子";
  MovesText.Text=$"{d.Moves} 步";CompletedText.Text=$"已完成 {d.Best.Count} / 30";HintCountText.Text=$"本局已用 {d.Hints} 次提示 · 保留最近 100 步撤销";
  BestText.Text=d.Best.TryGetValue(d.LevelId,out int best)?$"个人最佳  {best} 步（含使用提示的对局）":"完成后记录本关最佳步数";
  StatusText.Text=won?(d.LevelId==30?"颜色全部归位！可以重玩任意关卡，挑战更少步数。":"颜色全部归位！准备好开始下一关了吗？"):selected<0?"先点一个瓶子，再点目标瓶子。":$"已选 {selected+1} 号瓶，点击目标瓶；再次点击可取消。";
  NextButton.Visibility=won&&d.LevelId<30?Visibility.Visible:Visibility.Collapsed;UndoButton.IsEnabled=d.Undo.Count>0;HintButton.IsEnabled=!thinking&&!won;
  BottlesPanel.Columns=d.Board.Length<=6?3:4; BottlesPanel.Children.Clear();
  for(int i=0;i<d.Board.Length;i++)
  {
   int index=i;var tube=d.Board[i];bool done=tube.Length==4&&tube.All(c=>c==tube[0]);
   var stack=new StackPanel{HorizontalAlignment=HorizontalAlignment.Center};
   var fill=new StackPanel{VerticalAlignment=VerticalAlignment.Bottom};
   for(int k=tube.Length-1;k>=0;k--){int c=tube[k];fill.Children.Add(new Border{Height=30,Background=Brush(colors[c]),Child=new TextBlock{Text=((char)('A'+c)).ToString(),Foreground=Brush(c==3?"#1d1d1f":"#ffffff"),FontWeight=FontWeights.SemiBold,FontSize=12,TextAlignment=TextAlignment.Center,VerticalAlignment=VerticalAlignment.Center},BorderBrush=Brush("#ffffff"),BorderThickness=new Thickness(0,0,0,0.5)});}
   var glass=new Border{Width=70,Height=140,CornerRadius=new CornerRadius(7,7,24,24),BorderBrush=Brush(selected==i?"#0071e3":"#d2d2d7"),BorderThickness=new Thickness(selected==i?3:2),Background=Brush("#fbfbfd"),Padding=new Thickness(5,5,5,10),Child=fill};
   stack.Children.Add(glass);stack.Children.Add(new TextBlock{Text=$"{i+1}"+(done?"  ✓":""),HorizontalAlignment=HorizontalAlignment.Center,Margin=new Thickness(0,10,0,0),FontSize=13,Foreground=Brush("#6e6e73")});
   var button=new Button{Content=stack,Padding=new Thickness(12,8,12,8),Margin=new Thickness(6),Background=Brush(selected==i?"#eef5ff":"#ffffff"),BorderBrush=Brush(selected==i?"#0071e3":"#ffffff"),ToolTip=$"{i+1} 号瓶 · "+(tube.Length==0?"空瓶":string.Join("、",tube.Reverse().Select(c=>names[c])))};
   System.Windows.Automation.AutomationProperties.SetName(button,$"{i+1} 号瓶，"+(tube.Length==0?"空":string.Join(" ",tube.Reverse().Select(c=>(char)('A'+c)))));
   button.Click+=(_,_)=>SelectTube(index);BottlesPanel.Children.Add(button);
  }
  LevelsPanel.Children.Clear();for(int i=1;i<=30;i++){int id=i;var b=new Button{Content=$"{i}"+(d.Best.ContainsKey(i)?"•":""),Padding=new Thickness(0),MinHeight=34,Margin=new Thickness(2),FontSize=11,Background=Brush(i==d.LevelId?"#0071e3":"#f5f5f7"),Foreground=Brush(i==d.LevelId?"#ffffff":"#1d1d1f"),ToolTip=$"开始第 {i} 关"};b.Click+=(_,_)=>{game.Select(id);Changed();};LevelsPanel.Children.Add(b);}
 }
 void SelectTube(int i)
 {
  if(Engine.Won(game.Data.Board))return;
  if(selected==i){selected=-1;Render();return;}
  if(selected<0){if(game.Data.Board[i].Length==0){StatusText.Text="空瓶不能倒出颜色。先选择有颜色的瓶子。";return;}selected=i;Render();return;}
  int from=selected;if(!game.Pour(from,i)){StatusText.Text="这一步不能倒：目标需有空间，且为空瓶或顶层同色。";return;}
  Changed();BottlesPanel.Children[i].BeginAnimation(OpacityProperty,new DoubleAnimation(0.4,1,TimeSpan.FromMilliseconds(200)));
 }
 void UndoClick(object sender,RoutedEventArgs e){if(game.Undo())Changed();}
 void RestartClick(object sender,RoutedEventArgs e){game.Select(game.Data.LevelId);Changed();}
 void NextClick(object sender,RoutedEventArgs e){if(game.Data.LevelId<30){game.Select(game.Data.LevelId+1);Changed();}}
 async void HintClick(object sender,RoutedEventArgs e)
 {
  if(thinking)return;thinking=true;HintButton.IsEnabled=false;int token=revision;var board=Engine.Copy(game.Data.Board);StatusText.Text="正在寻找可完成本关的走法…";
  var solution=await Task.Run(()=>Engine.Solve(board));thinking=false;
  if(token!=revision){Render();return;}
  HintButton.IsEnabled=!Engine.Won(game.Data.Board);
  if(solution is {Length:>0}){game.Data.Hints++;selected=solution[0].From;Render();StatusText.Text=$"提示：{solution[0].From+1} 号 → {solution[0].To+1} 号。点击目标瓶完成这一步。";Persist();}
  else StatusText.Text="暂未找到解法。可以撤销几步再试，或重新开始本关。";
 }
 void KeyDownHandler(object sender,KeyEventArgs e)
 {
  if(e.Key==Key.Escape){selected=-1;Render();e.Handled=true;}
  else if(e.Key==Key.Z && Keyboard.Modifiers.HasFlag(ModifierKeys.Control)){if(game.Undo())Changed();e.Handled=true;}
  else {int i=e.Key>=Key.D1 && e.Key<=Key.D8?e.Key-Key.D1:e.Key>=Key.NumPad1 && e.Key<=Key.NumPad8?e.Key-Key.NumPad1:-1;if(i>=0&&i<game.Data.Board.Length){SelectTube(i);e.Handled=true;}}
 }
}

