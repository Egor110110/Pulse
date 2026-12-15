using System.Windows.Media.Animation;
using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using System.Windows.Interop;
using System.Runtime.InteropServices;
using Windows.Media.Control;
using NAudio.Wave;
using S=Windows.Media.Control.GlobalSystemMediaTransportControlsSession;
using M=Windows.Media.Control.GlobalSystemMediaTransportControlsSessionManager;
class Pulse {
[DllImport("user32.dll")] static extern IntPtr FindWindow(string c,string t);
[DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr h,out R r);
struct R{public int x,y,right,bottom;}
[DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr h,IntPtr z,int x,int y,int w,int height,int flags);
[DllImport("kernel32.dll")] static extern bool GetSystemTimes(out long i,out long k,out long u);
[DllImport("kernel32.dll")] static extern bool GlobalMemoryStatusEx([In,Out] long[] a);
Window w=(Window)System.Windows.Markup.XamlReader.Parse(@"
<Window xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' Width='216' Height='38' WindowStyle='None' ResizeMode='NoResize' ShowInTaskbar='False' AllowsTransparency='True' Background='Transparent' Topmost='True' ShowActivated='False' FontFamily='Segoe UI' Foreground='White' Title=''>
<Window.Resources>
<Style TargetType='Button'><Setter Property='Foreground' Value='White'/><Setter Property='Background' Value='#885D404F'/><Setter Property='Cursor' Value='Hand'/><Setter Property='Template'><Setter.Value><ControlTemplate TargetType='Button'><Border CornerRadius='4' Background='{TemplateBinding Background}' Padding='8,5'><ContentPresenter HorizontalAlignment='Center' VerticalAlignment='Center'/></Border><ControlTemplate.Triggers><Trigger Property='IsMouseOver' Value='True'><Setter Property='Opacity' Value='.78'/></Trigger><Trigger Property='IsEnabled' Value='False'><Setter Property='Opacity' Value='.45'/></Trigger></ControlTemplate.Triggers></ControlTemplate></Setter.Value></Setter></Style>
</Window.Resources>
<Border Name='card' HorizontalAlignment='Left' VerticalAlignment='Bottom' Width='216' Height='38' BorderBrush='#87F6CDDC' BorderThickness='1' CornerRadius='5' ClipToBounds='True'>
<Border.Background><LinearGradientBrush StartPoint='0,0' EndPoint='0.4,1'><GradientStop Color='#D6523749' Offset='0'/><GradientStop Color='#DE372331' Offset='1'/></LinearGradientBrush></Border.Background>
<DockPanel>
<Grid Name='strip' DockPanel.Dock='Bottom' Height='36' Background='Transparent' Cursor='Hand' Margin='9,0'>
<Border Width='26' Height='26' HorizontalAlignment='Left' CornerRadius='3' Background='#805D4052'><TextBlock Text='♫' FontSize='17' Foreground='#F2C5D4' HorizontalAlignment='Center'/></Border>
<Image Name='art' Width='26' Height='26' HorizontalAlignment='Left' Stretch='UniformToFill'/>
<StackPanel Margin='34,0,45,0' VerticalAlignment='Center'><TextBlock Name='song' Text='Нет музыки' FontWeight='SemiBold' TextTrimming='CharacterEllipsis'/><TextBlock Name='artist' Text='' Foreground='#E0C9D4' FontSize='10' TextTrimming='CharacterEllipsis'/></StackPanel>
<StackPanel Name='bars' Orientation='Horizontal' HorizontalAlignment='Right'/>
</Grid>
<StackPanel Name='panel' Visibility='Collapsed' Margin='13,8,13,4'>
<DockPanel><Button Name='quit' DockPanel.Dock='Right' Content='×' ToolTip='Закрыть'/><TextBlock Text='♫' Foreground='#EAC0CE' VerticalAlignment='Center' FontWeight='Bold'/></DockPanel>
<Slider Name='seek' Margin='0,10,0,0' IsMoveToPointEnabled='True' Maximum='1'/>
<DockPanel><TextBlock Name='end' DockPanel.Dock='Right'/><TextBlock Name='now'/></DockPanel>
<DockPanel Margin='0,7'><Button Name='prev' DockPanel.Dock='Left' FontFamily='Segoe MDL2 Assets' Content='&#xE892;' Width='40' ToolTip='Предыдущий трек'/><Button Name='next' DockPanel.Dock='Right' FontFamily='Segoe MDL2 Assets' Content='&#xE893;' Width='40' ToolTip='Следующий трек'/><Button Name='play' Margin='6,0' Height='32' Background='#E6B5C5' Foreground='#412B35' FontWeight='SemiBold'/></DockPanel>
<UniformGrid Columns='2' Height='32'><Button Name='cpu' Margin='0,0,3,0'/><Button Name='ram' Margin='3,0,0,0'/></UniformGrid>
</StackPanel></DockPanel></Border></Window>");
T F<T>(string n){return (T)w.FindName(n);}
M manager; S session; bool busy,open,visible,drag;
double start; string key; long idle,total;
WasapiLoopbackCapture capture; double[] levels=new double[6]; Border[] bars=new Border[6];
void Audio(){
try{
var c=new WasapiLoopbackCapture(); capture=c;
int step=c.WaveFormat.BlockAlign;
double[] low=new double[6]; double[] coeff={.012,.032,.08,.2,.48,1};
c.DataAvailable+=(o,e)=>{
double[] peak=new double[6];
for(int i=0;i+step<=e.BytesRecorded;i+=step){
double x=BitConverter.ToSingle(e.Buffer,i),last=0;
if(double.IsNaN(x)||Math.Abs(x)>8)continue;
for(int j=0;j<6;j++){low[j]+=coeff[j]*(x-low[j]);peak[j]=Math.Max(peak[j],Math.Abs(low[j]-last));last=low[j];}}
for(int j=0;j<6;j++)levels[j]=Math.Max(levels[j],Math.Min(1,Math.Sqrt(peak[j]*4)));
};
c.RecordingStopped+=(o,e)=>{capture=null;c.Dispose();};c.StartRecording();
}catch{capture=null;}
}
string Time(double s){return (int)(s/60)+":"+((int)s%60).ToString("00");}
async void Refresh(){
if(busy)return;busy=true;
var play=F<Button>("play");var seek=F<Slider>("seek");
try{
if(manager==null)manager=await M.RequestAsync();
session=manager.GetCurrentSession();
if(session==null){
key=null;F<Image>("art").Source=null;F<TextBlock>("song").Text="Нет музыки";F<TextBlock>("artist").Text="";play.Content="Включите музыку";F<Button>("prev").IsEnabled=F<Button>("next").IsEnabled=play.IsEnabled=seek.IsEnabled=false;seek.Value=0;F<TextBlock>("now").Text=F<TextBlock>("end").Text="–:––";return;}
var p=session.GetPlaybackInfo();bool on=p.PlaybackStatus==GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing;
F<Button>("prev").IsEnabled=p.Controls.IsPreviousEnabled; F<Button>("next").IsEnabled=p.Controls.IsNextEnabled;play.Content=on?"Ⅱ   Пауза":"▶   Продолжить";play.IsEnabled=p.Controls.IsPlayPauseToggleEnabled||(on?p.Controls.IsPauseEnabled:p.Controls.IsPlayEnabled);
var t=session.GetTimelineProperties();start=t.StartTime.TotalSeconds;
double len=Math.Max(0,t.EndTime.TotalSeconds-start),pos=t.Position.TotalSeconds-start;
if(on)pos+=(DateTimeOffset.Now-t.LastUpdatedTime).TotalSeconds*(p.PlaybackRate??1);
if(!drag){seek.Maximum=Math.Max(1,len);seek.Value=len>0?Math.Min(len,Math.Max(0,pos)):0;seek.IsEnabled=len>0&&p.Controls.IsPlaybackPositionEnabled;}
F<TextBlock>("now").Text=Time(seek.Value);F<TextBlock>("end").Text=len>0?Time(len):"–:––";
var a=await session.TryGetMediaPropertiesAsync();
string src=System.IO.Path.GetFileNameWithoutExtension(session.SourceAppUserModelId.Split('!')[0]);
F<TextBlock>("song").Text=String.IsNullOrEmpty(a.Title)?src:a.Title;
F<TextBlock>("artist").Text=String.IsNullOrEmpty(a.Artist)?src:a.Artist;
F<Grid>("strip").ToolTip=a.Title+"  ·  "+src;
string id=a.Title+a.Artist+src;
if(id!=key){key=id;F<Image>("art").Source=null;
if(a.Thumbnail!=null)using(var stream=await a.Thumbnail.OpenReadAsync())using(var input=System.IO.WindowsRuntimeStreamExtensions.AsStreamForRead(stream)){
var b=new BitmapImage();b.BeginInit();b.CacheOption=BitmapCacheOption.OnLoad;b.DecodePixelWidth=64;b.StreamSource=input;b.EndInit();F<Image>("art").Source=b;}}
}catch(Exception ex){if(test)Console.WriteLine(ex); }finally{busy=false;}
}
void Stats(){
long i,k,u;GetSystemTimes(out i,out k,out u);long sum=k+u;
if(sum>total)F<Button>("cpu").Content="ЦП   "+Math.Max(0,100-100*(i-idle)/(sum-total))+"%";idle=i;total=sum;
long[] m=new long[8];m[0]=64;if(GlobalMemoryStatusEx(m))F<Button>("ram").Content="ОЗУ   "+(m[0]>>32)+"%";
}
IntPtr hwnd;int ticks;bool test;
void Tick(){
R r;if(!GetWindowRect(FindWindow("Shell_TrayWnd",null),out r))return;
var screen=System.Windows.Forms.Screen.PrimaryScreen.Bounds;
double scale=PresentationSource.FromVisual(w).CompositionTarget.TransformToDevice.M11;
bool show=open||moving||test||screen.Bottom-r.y>12;
if(show){
int h=(int)(w.Height*scale);
int y=open||moving?screen.Bottom-h-5:r.y+Math.Max(0,(screen.Bottom-r.y-h)/2);
if(test)y=screen.Bottom-h-5;
SetWindowPos(hwnd,new IntPtr(-1),r.x+(int)(8*scale),y,0,0,17);
if(!visible){w.Opacity=1;visible=true;Refresh();Stats();}
for(int j=0;j<6;j++){bars[j].Height=4+21*levels[j];levels[j]*=.84;}
if(ticks%20==0){Refresh();Stats();}
}else if(visible){w.Opacity=0;visible=false;SetWindowPos(hwnd,IntPtr.Zero,0,screen.Bottom+4,0,0,21);}
if(ticks++%100==0&&capture==null)Audio();
}
int GetTray(){R r;GetWindowRect(FindWindow("Shell_TrayWnd",null),out r);return r.y;} bool moving;int revision;
void Toggle(){
open=!open;moving=true;int id=++revision;
var card=F<Border>("card");var panel=F<StackPanel>("panel");
w.Width=278;w.Height=206;
if(panel.Visibility!=Visibility.Visible){panel.Opacity=0;panel.Visibility=Visibility.Visible;}
panel.IsHitTestVisible=false;
double ms=open?245:185;
var ease=new CubicEase{EasingMode=EasingMode.EaseOut};
var height=new DoubleAnimation(card.Height,open?206:38,TimeSpan.FromMilliseconds(ms)){EasingFunction=ease};
height.Completed+=(o,e)=>{
if(id!=revision)return;
moving=false;panel.IsHitTestVisible=open;
if(!open){panel.Visibility=Visibility.Collapsed;w.Width=216;w.Height=38;}
if(test)Console.WriteLine("finished "+open+" "+card.ActualWidth+"x"+card.ActualHeight);
Tick();
};
card.BeginAnimation(FrameworkElement.WidthProperty,new DoubleAnimation(card.Width,open?278:216,TimeSpan.FromMilliseconds(ms)){EasingFunction=ease});
card.BeginAnimation(FrameworkElement.HeightProperty,height);
panel.BeginAnimation(UIElement.OpacityProperty,new DoubleAnimation(panel.Opacity,open?1:0,TimeSpan.FromMilliseconds(open?155:80)){BeginTime=TimeSpan.FromMilliseconds(open?65:0)});
Tick();
}
void Run(bool check){
test=check;
for(int j=0;j<6;j++){bars[j]=new Border{Width=4,Height=4,Margin=new Thickness(1),CornerRadius=new CornerRadius(2),Background=new SolidColorBrush(Color.FromRgb(236,(byte)(192-6*j),(byte)(210-4*j)))};F<StackPanel>("bars").Children.Add(bars[j]);}
F<Grid>("strip").MouseLeftButtonUp+=(o,e)=>Toggle();
w.Deactivated+=(o,e)=>{if(open&&!test)Toggle();};
F<Button>("quit").Click+=(o,e)=>w.Close();
foreach(string n in new[]{"cpu","ram"}){var b=F<Button>(n);b.ToolTip="Открыть диспетчер задач";b.Click+=(o,e)=>System.Diagnostics.Process.Start("taskmgr.exe");}
F<Button>("play").Click+=async(o,e)=>{try{var p=session.GetPlaybackInfo();if(p.Controls.IsPlayPauseToggleEnabled)await session.TryTogglePlayPauseAsync();else if(p.PlaybackStatus==GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing)await session.TryPauseAsync();else await session.TryPlayAsync();Refresh();}catch{}};
F<Button>("prev").Click+=async(o,e)=>{try{await session.TrySkipPreviousAsync();Refresh();}catch{}};F<Button>("next").Click+=async(o,e)=>{try{await session.TrySkipNextAsync();Refresh();}catch{}};var slider=F<Slider>("seek");slider.PreviewMouseLeftButtonDown+=(o,e)=>drag=true;
slider.PreviewMouseLeftButtonUp+=async(o,e)=>{try{await session.TryChangePlaybackPositionAsync(TimeSpan.FromSeconds(start+slider.Value).Ticks);}catch{}finally{drag=false;}};
w.Opacity=0;w.Top=SystemParameters.PrimaryScreenHeight+5;var app=new Application();app.MainWindow=w;w.Show();hwnd=new WindowInteropHelper(w).Handle;
var timer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(45)};timer.Tick+=(o,e)=>{Tick();if(test&&(ticks==14||ticks==26))Toggle();if(test&&ticks==45){Console.WriteLine("media="+(manager!=null)+" audio="+(capture!=null)+" "+F<Button>("cpu").Content+" "+F<Button>("ram").Content+" "+F<Button>("play").Content);Console.WriteLine("tray "+GetTray()+" height "+F<StackPanel>("panel").ActualHeight);var bmp=new RenderTargetBitmap(417,309,144,144,PixelFormats.Pbgra32);bmp.Render(w);
byte[] pixels=new byte[417*309*4];bmp.CopyPixels(pixels,417*4,0);
Console.WriteLine("corner alpha: "+pixels[3]+","+pixels[417*4-1]+","+pixels[pixels.Length-1]+","+pixels[417*308*4+3]+" background alpha: "+pixels[(417*8+210)*4+3]+" content desired: "+F<StackPanel>("panel").DesiredSize.Height+" allocated: "+F<StackPanel>("panel").RenderSize.Height);
timer.Stop();w.Close();}};timer.Start();if(test)app.Dispatcher.BeginInvoke(new Action(Toggle));app.Run();if(capture!=null)capture.StopRecording();Environment.Exit(0);
}
[STAThread]static void Main(string[] args){bool fresh;using(var mutex=new System.Threading.Mutex(true,"Local\\PulseWidget"+(Array.IndexOf(args,"--test")>=0?"Test":"")+"",out fresh)){if(fresh)new Pulse().Run(Array.IndexOf(args,"--test")>=0);}}
}






