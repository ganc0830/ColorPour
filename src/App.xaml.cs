using System.IO;
using System.Windows;
namespace ColorPour;
public partial class App : Application
{
    private System.Threading.Mutex? instance;
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        if(e.Args.Length == 2 && e.Args[0] == "--self-test") {
            try { File.WriteAllText(e.Args[1], SelfTests.Run()); Shutdown(0); }
            catch(Exception ex) { File.WriteAllText(e.Args[1], ex.ToString()); Shutdown(1); }
            return;
        }
        instance = new System.Threading.Mutex(true, "Local\\GC.ColorPour.v1", out bool created);
        if(!created) { ShowAlreadyOpen(); return; }
        var w = new MainWindow(); MainWindow = w; w.Show();
    }
    private void ShowAlreadyOpen()
    {
        var panel=new System.Windows.Controls.StackPanel{Margin=new Thickness(24)};
        panel.Children.Add(new System.Windows.Controls.TextBlock{Text="色彩倒瓶已打开",FontSize=24,FontWeight=FontWeights.SemiBold});
        panel.Children.Add(new System.Windows.Controls.TextBlock{Text="请切换到现有游戏窗口，继续之前的进度。",Margin=new Thickness(0,14,0,20)});
        var close=new System.Windows.Controls.Button{Content="知道了",HorizontalAlignment=HorizontalAlignment.Right};panel.Children.Add(close);
        var notice=new Window{Title="色彩倒瓶",Width=420,SizeToContent=SizeToContent.Height,ResizeMode=ResizeMode.NoResize,WindowStartupLocation=WindowStartupLocation.CenterScreen,Background=new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(245,245,247)),Foreground=(System.Windows.Media.Brush)FindResource("Ink"),FontFamily=new System.Windows.Media.FontFamily("SF Pro Text, PingFang SC, Microsoft YaHei"),Content=panel};
        close.Click+=(_,_)=>notice.Close();MainWindow=notice;notice.Show();
    }
    protected override void OnExit(ExitEventArgs e) { instance?.Dispose(); base.OnExit(e); }
}


