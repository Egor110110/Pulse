using System.Linq;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using System.Management;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;
using NAudio.CoreAudioApi;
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
partial class Pulse {
[DllImport("user32.dll")] static extern IntPtr FindWindow(string c,string t);
[DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr h,out R r);
struct R{public int x,y,right,bottom;}
[DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr h,IntPtr z,int x,int y,int w,int height,int flags);
[DllImport("kernel32.dll")] static extern bool GetSystemTimes(out long i,out long k,out long u);
[DllImport("kernel32.dll")] static extern bool GlobalMemoryStatusEx([In,Out] long[] a);
Window w=(Window)System.Windows.Markup.XamlReader.Parse(@"
<Window xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml' xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' Width='216' Height='38' WindowStyle='None' ResizeMode='NoResize' ShowInTaskbar='False' AllowsTransparency='True' Background='Transparent' Topmost='True' ShowActivated='False' FontFamily='Segoe UI' Foreground='White' Title=''>
<Window.Resources>
<Style TargetType='ScrollBar'>
 <Setter Property='Width' Value='9'/>
 <Setter Property='Template'><Setter.Value><ControlTemplate TargetType='ScrollBar'>
 <Grid Background='Transparent'>
 <Border Width='3' Background='#18FFFFFF' CornerRadius='1.5'/>
 <Track x:Name='PART_Track' Orientation='Vertical' IsDirectionReversed='True'>
 <Track.DecreaseRepeatButton><RepeatButton Command='ScrollBar.PageUpCommand' Opacity='0'/></Track.DecreaseRepeatButton>
 <Track.Thumb><Thumb Cursor='Hand'><Thumb.Template><ControlTemplate TargetType='Thumb'>
 <Grid Background='Transparent'><Border x:Name='pill' Width='4' CornerRadius='3' Opacity='.7' Background='{DynamicResource accent}'/></Grid>
 <ControlTemplate.Triggers><Trigger Property='IsMouseOver' Value='True'><Setter TargetName='pill' Property='Opacity' Value='1'/><Setter TargetName='pill' Property='Width' Value='6'/></Trigger></ControlTemplate.Triggers>
 </ControlTemplate></Thumb.Template></Thumb></Track.Thumb>
 <Track.IncreaseRepeatButton><RepeatButton Command='ScrollBar.PageDownCommand' Opacity='0'/></Track.IncreaseRepeatButton>
 </Track></Grid></ControlTemplate></Setter.Value></Setter>
</Style>
<SolidColorBrush x:Key='accent' Color='#E6B5C5'/>
<SolidColorBrush x:Key='soft' Color='#885D404F'/>
<Style TargetType='Slider'><Setter Property='Height' Value='20'/><Setter Property='Template'><Setter.Value><ControlTemplate TargetType='Slider'>
<Grid Background='Transparent'><Border Height='5' CornerRadius='2.5' Background='#38FFFFFF'/>
<Track x:Name='PART_Track'>
<Track.DecreaseRepeatButton><RepeatButton Command='Slider.DecreaseLarge'><RepeatButton.Template><ControlTemplate TargetType='RepeatButton'><Grid Background='Transparent'><Border Height='5' CornerRadius='2.5' Background='{DynamicResource accent}'/></Grid></ControlTemplate></RepeatButton.Template></RepeatButton></Track.DecreaseRepeatButton>
<Track.IncreaseRepeatButton><RepeatButton Command='Slider.IncreaseLarge'><RepeatButton.Template><ControlTemplate TargetType='RepeatButton'><Grid Background='Transparent'/></ControlTemplate></RepeatButton.Template></RepeatButton></Track.IncreaseRepeatButton>
<Track.Thumb><Thumb Width='14' Cursor='Hand'><Thumb.Template><ControlTemplate TargetType='Thumb'><Grid Background='Transparent'><Ellipse Width='12' Height='12' Stroke='White' StrokeThickness='2' Fill='{DynamicResource accent}'/></Grid></ControlTemplate></Thumb.Template></Thumb></Track.Thumb>
</Track></Grid></ControlTemplate></Setter.Value></Setter></Style>
<Style TargetType='Button'><Setter Property='Foreground' Value='White'/><Setter Property='Background' Value='{DynamicResource soft}'/><Setter Property='Cursor' Value='Hand'/><Setter Property='Template'><Setter.Value><ControlTemplate TargetType='Button'><Border CornerRadius='4' Background='{TemplateBinding Background}' Padding='8,5'><ContentPresenter HorizontalAlignment='Center' VerticalAlignment='Center'/></Border><ControlTemplate.Triggers><Trigger Property='IsMouseOver' Value='True'><Setter Property='Opacity' Value='.78'/></Trigger><Trigger Property='IsEnabled' Value='False'><Setter Property='Opacity' Value='.45'/></Trigger></ControlTemplate.Triggers></ControlTemplate></Setter.Value></Setter></Style>
</Window.Resources>
<Border Name='card' HorizontalAlignment='Left' VerticalAlignment='Bottom' Width='216' Height='38' BorderBrush='#87F6CDDC' BorderThickness='1' CornerRadius='5' ClipToBounds='True'>
<Border.Background><LinearGradientBrush StartPoint='0,0' EndPoint='0.4,1'><GradientStop Color='#D6523749' Offset='0'/><GradientStop Color='#DE372331' Offset='1'/></LinearGradientBrush></Border.Background>
<DockPanel>
<Grid Name='strip' DockPanel.Dock='Bottom' Height='36' Background='Transparent' Cursor='Hand' Margin='9,0'>
<Border Width='26' Height='26' HorizontalAlignment='Left' CornerRadius='3' Background='{DynamicResource soft}'><TextBlock Text='♫' FontSize='17' Foreground='{DynamicResource accent}' HorizontalAlignment='Center'/></Border>
<Image Name='art' Width='26' Height='26' HorizontalAlignment='Left' Stretch='UniformToFill'/>
<StackPanel Margin='34,0,45,0' VerticalAlignment='Center'><TextBlock Name='song' Text='Нет музыки' FontWeight='SemiBold' TextTrimming='CharacterEllipsis'/><TextBlock Name='artist' Text='' Foreground='#DFEEEEEE' FontSize='10' TextTrimming='CharacterEllipsis'/></StackPanel>
<Polyline Name='wave' Width='38' Height='26' StrokeThickness='2' Stroke='{DynamicResource accent}' HorizontalAlignment='Right' Visibility='Collapsed'/><StackPanel Name='bars' Orientation='Horizontal' HorizontalAlignment='Right'/>
</Grid>
<StackPanel Name='panel' Visibility='Collapsed' Margin='13,8,13,4'>
<DockPanel Height='28'>
<Button Name='mini' DockPanel.Dock='Right' Content='−' Width='31' ToolTip='Свернуть на панель'/>
<Button Name='gear' DockPanel.Dock='Right' Content='&#xE713;' FontFamily='Segoe MDL2 Assets' Width='31' Margin='4,0' ToolTip='Настройки'/>
<Button Name='pin' DockPanel.Dock='Right' Content='&#xE718;' FontFamily='Segoe MDL2 Assets' Width='31' ToolTip='Закрепить поверх окон'/>
<Ellipse Name='dot' DockPanel.Dock='Right' Width='7' Height='7' Margin='3' Fill='#FF505B' Visibility='Collapsed'/><TextBlock Name='title' Text='♫   Pulse' Padding='0,5' Background='Transparent' Cursor='SizeAll' Foreground='{DynamicResource accent}' FontWeight='Bold'/>
</DockPanel>
<ScrollViewer Name='prefs' Visibility='Collapsed' Height='345' VerticalScrollBarVisibility='Auto' HorizontalScrollBarVisibility='Disabled'><StackPanel Margin='0,0,6,0'>
<TextBlock Text='Цвет · HEX или R, G, B' Margin='0,8,0,3'/>
<DockPanel><Button DockPanel.Dock='Right' Name='apply' Content='OK' Margin='1,3'/><TextBox Name='hex' VerticalContentAlignment='Center' Padding='5' Margin='0,3' Background='#332E35' Foreground='White'/></DockPanel>
<CheckBox Name='auto' Foreground='White' Margin='0,5,8,4' Content='Цвет обложки'/><Button Name='viz' Content='Столбики' Margin='1,3'/><Button Name='glass' Content='Стекло' Margin='1,3'/><TextBlock Name='zoomText' Text='Размер' Margin='0,5,0,0'/><Slider Name='zoom' Minimum='80' Maximum='120' Value='100' IsMoveToPointEnabled='True' IsSnapToTickEnabled='True'/><TextBlock Name='roundText' Text='Углы' Margin='0,5,0,0'/><Slider Name='round' Minimum='0' Maximum='18' Value='5' IsMoveToPointEnabled='True' IsSnapToTickEnabled='True'/><TextBlock Name='speedText' Text='Анимация' Margin='0,5,0,0'/><Slider Name='speed' Minimum='50' Maximum='200' Value='100' IsMoveToPointEnabled='True' IsSnapToTickEnabled='True'/>
<DockPanel Margin='0,9,0,0'><TextBlock Name='pct' DockPanel.Dock='Right'/><TextBlock Text='Прозрачность'/></DockPanel>
<Slider Name='alpha' Maximum='75' IsMoveToPointEnabled='True' IsSnapToTickEnabled='True'/>
<StackPanel Orientation='Horizontal' Margin='0,7,0,11'><CheckBox Name='c' Foreground='White' Content='ЦП' Width='110'/><CheckBox Name='r' Foreground='White' Content='ОЗУ'/></StackPanel>
<WrapPanel><CheckBox Name='gpu' Foreground='White' Margin='0,5,8,4' Content='ГП'/><CheckBox Name='temp' Foreground='White' Margin='0,5,8,4' Content='Температуры'/></WrapPanel>
<CheckBox Name='hide' Foreground='White' Margin='0,5,8,4' Content='Скрывать в полном экране'/><CheckBox Name='lyrics' Foreground='White' Margin='0,5,8,4' Content='Синхронный текст'/><TextBlock TextWrapping='Wrap' Foreground='#DDCCCC' Text='Название и исполнитель отправляются в LRCLIB, затем при необходимости в Better Lyrics.'/>
<DockPanel><Button Name='cancelSleep' DockPanel.Dock='Right' Content='×' ToolTip='Отменить таймер' Margin='2,3'/><Button Name='sleep' Content='Таймер сна' Margin='1,3'/></DockPanel><Button Name='save' Content='Сохранить оформление' Margin='1,3'/><StackPanel Name='saved'/>
<Button Name='updates' Content='Проверка обновлений…' Margin='1,3'/>
<Button Name='reset' Content='Сбросить настройки' ToolTip='Сохранённые оформления останутся' Height='28' Margin='0,5,0,6'/>
<CheckBox Name='startup' Foreground='White' Margin='0,5,8,4' Content='Запускать с Windows'/>
<Button Name='quit' Content='Закрыть виджет' Height='28'/>
</StackPanel></ScrollViewer>
<StackPanel Name='music'>
<Slider Name='seek' Margin='0,10,0,0' IsMoveToPointEnabled='True' Maximum='1'/>
<DockPanel><TextBlock Name='end' DockPanel.Dock='Right'/><TextBlock Name='now'/></DockPanel>
<DockPanel Margin='0,7'><Button Name='prev' DockPanel.Dock='Left' FontFamily='Segoe MDL2 Assets' Content='&#xE892;' Width='40' ToolTip='Предыдущий трек'/><Button Name='next' DockPanel.Dock='Right' FontFamily='Segoe MDL2 Assets' Content='&#xE893;' Width='40' ToolTip='Следующий трек'/><Button Name='play' Margin='6,0' Height='32' Background='{DynamicResource accent}' Foreground='#412B35' FontWeight='SemiBold'/></DockPanel>
<StackPanel Name='lines' Height='54' Visibility='Collapsed'><TextBlock Name='line' Height='34' TextWrapping='Wrap' TextTrimming='CharacterEllipsis' TextAlignment='Center' FontWeight='SemiBold' Foreground='{DynamicResource accent}'/><TextBlock Name='after' TextAlignment='Center' Opacity='.65' TextTrimming='CharacterEllipsis'/></StackPanel>
<TextBlock Name='sensors' Height='24' Visibility='Collapsed' TextAlignment='Center'/>
<Button Name='cpu' Height='26' Margin='0,0,0,3'/><Button Name='ram' Height='26' Margin='0,0,0,3'/></StackPanel>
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
if(session==null){if(key!=null){cover=null;ClearLines();Paint(false);}
key=null;F<Image>("art").Source=null;F<TextBlock>("song").Text="Нет музыки";F<TextBlock>("artist").Text="";play.Content="Включите музыку";F<Button>("prev").IsEnabled=F<Button>("next").IsEnabled=play.IsEnabled=seek.IsEnabled=false;seek.Value=0;F<TextBlock>("now").Text=F<TextBlock>("end").Text="–:––";return;}
var p=session.GetPlaybackInfo();bool on=p.PlaybackStatus==GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing;
F<Button>("prev").IsEnabled=p.Controls.IsPreviousEnabled; F<Button>("next").IsEnabled=p.Controls.IsNextEnabled;Label(play,on?"Ⅱ   Пауза":"▶   Продолжить");play.IsEnabled=p.Controls.IsPlayPauseToggleEnabled||(on?p.Controls.IsPauseEnabled:p.Controls.IsPlayEnabled);
var t=session.GetTimelineProperties();start=t.StartTime.TotalSeconds;
double len=Math.Max(0,t.EndTime.TotalSeconds-start),pos=t.Position.TotalSeconds-start;
if(on)pos+=(DateTimeOffset.Now-t.LastUpdatedTime).TotalSeconds*(p.PlaybackRate??1);
if(!drag){seek.Maximum=Math.Max(1,len);seek.Value=len>0?Math.Min(len,Math.Max(0,pos)):0;seek.IsEnabled=len>0&&p.Controls.IsPlaybackPositionEnabled;}
if(!drag){syncTime=DateTime.UtcNow;syncRate=on?(p.PlaybackRate??1):0;}F<TextBlock>("now").Text=Time(seek.Value);F<TextBlock>("end").Text=len>0?Time(len):"–:––";
var a=await session.TryGetMediaPropertiesAsync();
string src=System.IO.Path.GetFileNameWithoutExtension(session.SourceAppUserModelId.Split('!')[0]);
F<TextBlock>("song").Text=String.IsNullOrEmpty(a.Title)?src:a.Title;
if(DateTime.Now>=volEnd)F<TextBlock>("artist").Text=String.IsNullOrEmpty(a.Artist)?src:a.Artist;
F<Grid>("strip").ToolTip=a.Title+"  ·  "+src;
string id=a.Title+a.Artist+src;
if(!test&&matchedKey==id){F<TextBlock>("song").Text=matchedTitle;if(DateTime.Now>=volEnd)F<TextBlock>("artist").Text=matchedArtist;}if(id!=key){Slide(F<Grid>("strip"),direction*22);key=id;cover=null;Paint(false);ClearLines();Fetch(a.Title,a.Artist);F<Image>("art").Source=null;
if(a.Thumbnail!=null)using(var stream=await a.Thumbnail.OpenReadAsync())using(var input=System.IO.WindowsRuntimeStreamExtensions.AsStreamForRead(stream)){
var b=new BitmapImage();b.BeginInit();b.CacheOption=BitmapCacheOption.OnLoad;b.DecodePixelWidth=64;b.StreamSource=input;b.EndInit();F<Image>("art").Source=b;Cover(b);}}
}catch(Exception ex){if(test)Console.WriteLine(ex); }finally{busy=false;}
}
void Stats(){
long i,k,u;GetSystemTimes(out i,out k,out u);long sum=k+u;
if(sum>total)F<Button>("cpu").Content="ЦП   "+Math.Max(0,100-100*(i-idle)/(sum-total))+"%";idle=i;total=sum;
long[] m=new long[8];m[0]=64;if(GlobalMemoryStatusEx(m))F<Button>("ram").Content="ОЗУ   "+(m[0]>>32)+"%";
}
IntPtr hwnd;int ticks;bool test;

void Reveal(bool show){
if(!show){
 if(visible){visible=false;SetWindowPos(hwnd,IntPtr.Zero,0,0,0,0,151);}
 return;
}
if(visible)return;
visible=true;
var card=F<Border>("card");
var shift=new TranslateTransform();
card.RenderTransform=shift;
var duration=TimeSpan.FromMilliseconds(145/rate);
shift.BeginAnimation(TranslateTransform.YProperty,new DoubleAnimation(9,0,duration){FillBehavior=FillBehavior.Stop,EasingFunction=new QuadraticEase{EasingMode=EasingMode.EaseOut}});
Stats();w.Dispatcher.BeginInvoke(DispatcherPriority.Background,new Action(Refresh));
}
int dockInset;
int Inset(R tray,double scale){
int height=tray.bottom-tray.y;
if(height<24*scale||height>120*scale)height=(int)Math.Ceiling(48*scale);
return height+(int)Math.Ceiling(6*scale);
}
[DllImport("user32.dll")]static extern short GetAsyncKeyState(int button);
bool pressed;
bool dismissed,waitForTray; DateTime previewUntil;
void Dismiss(){
 if(!open||pinned)return;
 dismissed=true;
 Toggle();
}
void Outside(bool down,bool inside){
bool click=down&&!pressed;pressed=down;
if(click&&!inside)Dismiss();
}
void Tick(){
if(!test&&open){
R bounds;var cursor=System.Windows.Forms.Cursor.Position;
if(GetWindowRect(hwnd,out bounds))Outside(GetAsyncKeyState(1)<0||GetAsyncKeyState(2)<0||GetAsyncKeyState(4)<0,
cursor.X>=bounds.x&&cursor.X<bounds.right&&cursor.Y>=bounds.y&&cursor.Y<bounds.bottom);
}else pressed=false;
R r;if(!GetWindowRect(FindWindow("Shell_TrayWnd",null),out r))return;
var screen=System.Windows.Forms.Screen.PrimaryScreen.Bounds;
double scale=PresentationSource.FromVisual(w).CompositionTarget.TransformToDevice.M11;
bool menu=StartVisible();
if(previewUntil==DateTime.MinValue)previewUntil=DateTime.UtcNow.AddSeconds(4);
if(open)previewUntil=new DateTime(1);
bool preview=!test&&!open&&!moving&&DateTime.UtcNow<previewUntil;
bool trayShown=screen.Bottom-r.y>3;
if(waitForTray){
 if(!trayShown||menu||System.Windows.Forms.Screen.PrimaryScreen.WorkingArea.Bottom<screen.Bottom)waitForTray=false;
 else trayShown=false;
}
bool show=preview||open||moving||test||menu||trayShown;
if(!test&&!trayShown&&!menu&&On("hide")&&Full())show=false;
if(show){
int h=(int)(w.Height*scale);
if(!open&&!moving)dockInset=0;if(dockInset==0)dockInset=Inset(r,scale);int y=open||moving?screen.Bottom-h-dockInset+LiftOffset():r.y+Math.Max(0,(r.bottom-r.y-h)/2);
if(preview&&!trayShown&&!menu)y=screen.Bottom-h-5;else if(menu&&!moving&&!open)y=screen.Bottom-h-(int)(54*scale);else if(test&&!open&&!moving)y=screen.Bottom-h-5;
if(!floating){
if(w.WindowState==WindowState.Minimized)w.WindowState=WindowState.Normal;
SetWindowPos(hwnd,new IntPtr(-1),r.x+(int)(8*scale),y,0,0,81);
}else if(!visible||pinned)SetWindowPos(hwnd,pinned?new IntPtr(-1):IntPtr.Zero,0,0,0,0,pinned?83:87);
Reveal(true);
Visualize();for(int j=0;j<6;j++){bars[j].Height=viz==1?4:4+21*levels[j];levels[j]*=test?.84:.944;}
if(ticks%(test?20:60)==0){Refresh();Stats();}
}else Reveal(false);
if(ticks++%(test?100:300)==0&&capture==null)w.Dispatcher.BeginInvoke(DispatcherPriority.Background,new Action(Audio));
}
int GetTray(){R r;GetWindowRect(FindWindow("Shell_TrayWnd",null),out r);return r.y;} bool moving;int revision;
bool pinned,floating,prefs,menuActive;
int direction=1,index;
string[] palette={"#E6B5C5","#C7B4FF","#A9CEFA","#93DBBF","#FFCB99","#CCD1DB","#101010"};
string path=System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"PulseWidget.ini");
[DllImport("user32.dll")]static extern IntPtr GetForegroundWindow();
[DllImport("user32.dll")]static extern uint GetWindowThreadProcessId(IntPtr h,out int pid);
IntPtr lastWindow;
bool StartVisible(){
var h=GetForegroundWindow();if(lastWindow!=h){
lastWindow=h;menuActive=false;
try{int pid;GetWindowThreadProcessId(h,out pid);using(var proc=System.Diagnostics.Process.GetProcessById(pid))menuActive=proc.ProcessName=="StartMenuExperienceHost"||proc.ProcessName=="SearchHost";}catch{}
}return menuActive;}
void Slide(UIElement obj,double x){
var t=new TranslateTransform();obj.RenderTransform=t;
t.BeginAnimation(TranslateTransform.XProperty,new DoubleAnimation(x,0,TimeSpan.FromMilliseconds((300)/rate)){EasingFunction=new CubicEase{EasingMode=EasingMode.EaseOut}});
obj.BeginAnimation(UIElement.OpacityProperty,new DoubleAnimation(.12,1,TimeSpan.FromMilliseconds((240)/rate)){FillBehavior=FillBehavior.Stop});
}
async void Label(Button b,string value){
if((string)b.Content==value)return;
if(b.Content!=null){b.BeginAnimation(UIElement.OpacityProperty,new DoubleAnimation(1,.2,TimeSpan.FromMilliseconds((90)/rate)));await System.Threading.Tasks.Task.Delay((int)(95/rate));}
b.Content=value;Slide(b,5);
}
bool On(string n){return F<CheckBox>(n).IsChecked==true;}
double SizeY(){return prefs?430:176+(On("lyrics")?54:0)+(On("gpu")||On("temp")?24:0)+(On("c")?29:0)+(On("r")?29:0);}
void Layout(){
if(!open||moving)return;
var card=F<Border>("card");double h=SizeY()*zoom;
double top=w.Top+w.Height-h;
card.BeginAnimation(FrameworkElement.HeightProperty,null);card.Height=SizeY();w.Height=h;w.Width=278*zoom;
w.Top=Math.Max(0,Math.Min(top,SystemParameters.PrimaryScreenHeight-h-dockInset/PresentationSource.FromVisual(w).CompositionTarget.TransformToDevice.M11));
}
void Settings(bool enabled){
if(enabled){var view=F<ScrollViewer>("prefs");view.ApplyTemplate();var bar=view.Template.FindName("PART_VerticalScrollBar",view) as System.Windows.Controls.Primitives.ScrollBar;if(bar!=null){bar.Width=9;bar.MinWidth=0;bar.Style=(Style)w.Resources[typeof(System.Windows.Controls.Primitives.ScrollBar)];bar.Template=(ControlTemplate)((Setter)bar.Style.Setters[1]).Value;}view.ScrollToTop();}prefs=enabled;F<ScrollViewer>("prefs").Visibility=prefs?Visibility.Visible:Visibility.Collapsed;
F<StackPanel>("music").Visibility=prefs?Visibility.Collapsed:Visibility.Visible;
F<Button>("gear").Content=prefs?"\uE72B":"\uE713";F<Button>("gear").ToolTip=prefs?"К плееру":"Настройки";Layout();
}
void Paint(bool save){
var color=(Color)ColorConverter.ConvertFromString(On("auto")&&cover!=null?cover:manual);
bool black=color.R+color.B+color.G<80;if(black)color=Colors.WhiteSmoke;var brush=new SolidColorBrush(color);w.Resources["accent"]=brush;
w.Resources["soft"]=new SolidColorBrush(color){Opacity=.18};
foreach(var b in bars)b.Background=brush;
var card=F<Border>("card");card.BorderBrush=new SolidColorBrush(color){Opacity=.52};
double a=F<Slider>("alpha").Value;
Func<double,Color> shade=k=>Color.FromArgb((byte)(255*(100-a)/100),(byte)(10+k*color.R),(byte)(6+k*color.G),(byte)(11+k*color.B));
card.Background=new LinearGradientBrush(black?Color.FromArgb((byte)(255*(100-a)/100),16,16,16):shade(.31),black?Color.FromArgb((byte)(255*(100-a)/100),0,0,0):shade(.18),75);
F<TextBlock>("pct").Text=a+"%";
F<Button>("cpu").Visibility=On("c")?Visibility.Visible:Visibility.Collapsed;
F<Button>("ram").Visibility=On("r")?Visibility.Visible:Visibility.Collapsed;
Extras(save);
F<Button>("pin").Foreground=pinned?Brushes.Black:Brushes.White;
F<Button>("pin").Background=pinned?brush:(Brush)w.Resources["soft"];
F<Button>("pin").ToolTip=pinned?"Открепить":"Закрепить поверх окон";
if(save&&!test)try{System.IO.File.WriteAllLines(path,new[]{index.ToString(),a.ToString(),On("c").ToString(),On("r").ToString(),pinned.ToString()});}catch{}
}
void Setup(){
var alpha=F<Slider>("alpha");alpha.Value=15;
F<CheckBox>("c").IsChecked=F<CheckBox>("r").IsChecked=true;
if(!test)try{var data=System.IO.File.ReadAllLines(path);index=Math.Max(0,Math.Min(palette.Length-1,int.Parse(data[0])));alpha.Value=int.Parse(data[1]);F<CheckBox>("c").IsChecked=bool.Parse(data[2]);F<CheckBox>("r").IsChecked=bool.Parse(data[3]);pinned=bool.Parse(data[4]);}catch{}
Init2();
Paint(false);
var saveTimer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(220)};saveTimer.Tick+=(o,e)=>{saveTimer.Stop();Paint(true);};
alpha.ValueChanged+=(o,e)=>{Paint(false);saveTimer.Stop();saveTimer.Start();};alpha.AddHandler(UIElement.MouseLeftButtonUpEvent,new System.Windows.Input.MouseButtonEventHandler((o,e)=>Paint(true)),true);alpha.KeyUp+=(o,e)=>Paint(true);
foreach(string n in new[]{"c","r"})F<CheckBox>(n).Click+=(o,e)=>Paint(true);
F<Button>("gear").Click+=(o,e)=>Settings(!prefs);
F<Button>("mini").Click+=(o,e)=>{if(!open)return;pinned=false;Paint(true);Toggle();};
F<Button>("pin").Click+=(o,e)=>{pinned=!pinned;w.Topmost=pinned;Paint(true);};
F<TextBlock>("title").MouseLeftButtonDown+=(o,e)=>{if(open&&!moving)try{w.DragMove();Layout();}catch(InvalidOperationException){}};
F<Slider>("seek").ValueChanged+=(o,e)=>{if(drag)F<TextBlock>("now").Text=Time(e.NewValue);};
w.PreviewMouseLeftButtonDown+=(o,e)=>{
var visual=e.OriginalSource as DependencyObject;while(visual!=null&&!(visual is Button)&&visual is Visual)visual=VisualTreeHelper.GetParent(visual);var b=visual as Button;if(b==null)return;
var t=new ScaleTransform();b.RenderTransformOrigin=new Point(.5,.5);b.RenderTransform=t;
var a=new DoubleAnimation(1,.9,TimeSpan.FromMilliseconds((85)/rate)){AutoReverse=true};
t.BeginAnimation(ScaleTransform.ScaleXProperty,a);t.BeginAnimation(ScaleTransform.ScaleYProperty,a);
};
}
double liftFrom,liftMs;
readonly System.Diagnostics.Stopwatch liftClock=new System.Diagnostics.Stopwatch();
int LiftOffset(){
 if(!open||!moving||!liftClock.IsRunning)return 0;
 double t=Math.Min(1,liftClock.Elapsed.TotalMilliseconds/liftMs);
 double u=t-1;
 return (int)Math.Round(liftFrom*(-3.3*u*u*u-2.3*u*u));
}
void LiftFrame(object sender,EventArgs e){
 if(!moving||!open)return;
 var screen=System.Windows.Forms.Screen.PrimaryScreen.Bounds;
 double dpi=PresentationSource.FromVisual(w).CompositionTarget.TransformToDevice.M11;
 int y=screen.Bottom-(int)(w.Height*dpi)-dockInset+LiftOffset();
 SetWindowPos(hwnd,new IntPtr(-1),screen.Left+(int)(8*dpi),y,0,0,17);
}
void BeginLift(double ms){
 CompositionTarget.Rendering-=LiftFrame;
 liftClock.Reset();
 R box;
 if(!open||!GetWindowRect(hwnd,out box))return;
 int bottom=System.Windows.Forms.Screen.PrimaryScreen.Bounds.Bottom;
 liftFrom=Math.Max(0,Math.Min(dockInset,box.bottom-bottom+dockInset));
 liftMs=ms/rate;
 liftClock.Start();
 CompositionTarget.Rendering+=LiftFrame;
}

void Toggle(){
open=!open;moving=true;if(open){floating=false;Settings(false);w.Topmost=true;}int id=++revision;
var card=F<Border>("card");var panel=F<StackPanel>("panel");
if(open){dismissed=false;waitForTray=false;card.BeginAnimation(UIElement.OpacityProperty,null);}
if(dismissed){
 floating=true;
 card.BeginAnimation(UIElement.OpacityProperty,new DoubleAnimation(1,0,TimeSpan.FromMilliseconds(175/rate)){EasingFunction=new QuadraticEase{EasingMode=EasingMode.EaseIn}});
}
double ms=open?410:(dismissed?185:240);BeginLift(ms);w.Width=278*zoom;if(open)w.Height=SizeY()*zoom;
if(panel.Visibility!=Visibility.Visible){panel.Opacity=0;panel.Visibility=Visibility.Visible;}
panel.IsHitTestVisible=false;

var ease=new QuadraticEase{EasingMode=EasingMode.EaseInOut};
var height=new DoubleAnimation(card.Height,open?SizeY():38,TimeSpan.FromMilliseconds((ms)/rate)){EasingFunction=ease};
height.Completed+=(o,e)=>{
if(id!=revision)return;
CompositionTarget.Rendering-=LiftFrame;liftClock.Reset();if(open)LiftFrame(null,EventArgs.Empty);moving=false;panel.IsHitTestVisible=open;
if(open){floating=true;if(!test)w.Activate();w.Topmost=pinned;Layout();}if(!open){
 if(dismissed){
  waitForTray=true;
  Reveal(false);
  SetWindowPos(hwnd,IntPtr.Zero,0,System.Windows.Forms.Screen.PrimaryScreen.Bounds.Bottom+5,0,0,21);
 }
 floating=false;panel.Visibility=Visibility.Collapsed;w.Width=216*zoom;w.Height=38*zoom;
 w.Topmost=true;
 if(dismissed){card.BeginAnimation(UIElement.OpacityProperty,null);dismissed=false;}
}
if(test)Console.WriteLine("finished "+open+" "+card.ActualWidth+"x"+card.ActualHeight);
Tick();
};
card.BeginAnimation(FrameworkElement.WidthProperty,new DoubleAnimation(card.Width,open?278:216,TimeSpan.FromMilliseconds((ms)/rate)){EasingFunction=ease});
card.BeginAnimation(FrameworkElement.HeightProperty,height);
panel.BeginAnimation(UIElement.OpacityProperty,new DoubleAnimation(panel.Opacity,open?1:0,TimeSpan.FromMilliseconds((open?215:115)/rate)){BeginTime=TimeSpan.FromMilliseconds((open?130:0)/rate)});
Tick();
}
void Run(bool check){
test=check;System.Net.ServicePointManager.SecurityProtocol=System.Net.SecurityProtocolType.Tls12;
for(int j=0;j<6;j++){bars[j]=new Border{Width=4,Height=4,Margin=new Thickness(1),CornerRadius=new CornerRadius(2),Background=new SolidColorBrush(Color.FromRgb(236,(byte)(192-6*j),(byte)(210-4*j)))};F<StackPanel>("bars").Children.Add(bars[j]);}
Setup();w.Width=216*zoom;w.Height=38*zoom;F<Grid>("strip").MouseLeftButtonUp+=(o,e)=>Toggle();
w.Deactivated+=(o,e)=>{if(!test)Dismiss();};
F<Button>("reset").Click+=(o,e)=>ResetPrefs();
F<Button>("quit").Click+=(o,e)=>w.Close();
foreach(string n in new[]{"cpu","ram"}){var b=F<Button>(n);b.ToolTip="Открыть диспетчер задач";b.Click+=(o,e)=>System.Diagnostics.Process.Start("taskmgr.exe");}
F<Button>("play").Click+=async(o,e)=>{try{var p=session.GetPlaybackInfo();if(p.Controls.IsPlayPauseToggleEnabled)await session.TryTogglePlayPauseAsync();else if(p.PlaybackStatus==GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing)await session.TryPauseAsync();else await session.TryPlayAsync();Refresh();}catch{}};
F<Button>("prev").Click+=async(o,e)=>{try{direction=-1;await session.TrySkipPreviousAsync();Refresh();}catch{}};F<Button>("next").Click+=async(o,e)=>{try{direction=1;await session.TrySkipNextAsync();Refresh();}catch{}};var slider=F<Slider>("seek");slider.PreviewMouseLeftButtonDown+=(o,e)=>drag=true;
slider.AddHandler(UIElement.PreviewMouseLeftButtonUpEvent,new System.Windows.Input.MouseButtonEventHandler(async(o,e)=>{try{await session.TryChangePlaybackPositionAsync(TimeSpan.FromSeconds(start+slider.Value).Ticks);}catch{}finally{drag=false;}}),true);
w.Opacity=1;w.Top=SystemParameters.PrimaryScreenHeight+5;var app=new Application();app.MainWindow=w;w.Show();hwnd=new WindowInteropHelper(w).Handle;Glass();
var timer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(test?45:15)};timer.Tick+=(o,e)=>{Tick();if(test&&ticks<10)Console.WriteLine("frame "+F<Border>("card").ActualHeight+" "+F<Border>("card").Opacity);if(test&&ticks==12){R box;GetWindowRect(hwnd,out box);Console.WriteLine("bottom="+box.bottom+" reserved="+dockInset+" screen="+System.Windows.Forms.Screen.PrimaryScreen.Bounds.Bottom);foreach(int pos in new[]{1008,1040,1078})Console.WriteLine("inset="+Inset(new R{y=pos,bottom=pos+72},1.5));}if(test&&ticks==10){F<CheckBox>("gpu").IsChecked=true;F<CheckBox>("temp").IsChecked=true;Sensors();F<Slider>("zoom").Value=110;glass=1;Glass();viz=2;Visualize();F<TextBox>("hex").Text="220, 100, 130";F<Button>("apply").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));Console.WriteLine("RGB "+manual+" scale "+zoom);glass=0;Glass();F<Slider>("zoom").Value=100;index=6;Paint(false);Settings(true);w.UpdateLayout();Console.WriteLine("prefs "+w.Height+" desired "+F<StackPanel>("panel").DesiredSize.Height);foreach(string n in new[]{"c","r"}){F<CheckBox>(n).IsChecked=false;Paint(false);Settings(false);w.UpdateLayout();Console.WriteLine("height "+w.Height+" desired "+F<StackPanel>("panel").DesiredSize.Height);}F<CheckBox>("c").IsChecked=F<CheckBox>("r").IsChecked=true;Paint(false);Layout();}if(test&&(ticks==14||ticks==26))Toggle();if(test&&ticks==32){F<CheckBox>("lyrics").IsChecked=true;Fetch("AC DC   Highway To Hell","Lore Perez 1");}if(test&&ticks==180){Clock();Console.WriteLine("line "+F<TextBlock>("line").Text.Length);Console.WriteLine("timestamps "+lrc.Count);Console.WriteLine("sensor "+F<TextBlock>("sensors").Text+" update "+F<Button>("updates").Content);Console.WriteLine("media="+(manager!=null)+" audio="+(capture!=null)+" "+F<Button>("cpu").Content+" "+F<Button>("ram").Content+" "+F<Button>("play").Content);Console.WriteLine("tray "+GetTray()+" height "+F<StackPanel>("panel").ActualHeight);var bmp=new RenderTargetBitmap(417,351,144,144,PixelFormats.Pbgra32);bmp.Render(w);
byte[] pixels=new byte[417*351*4];bmp.CopyPixels(pixels,417*4,0);
Console.WriteLine("corner alpha: "+pixels[3]+","+pixels[417*4-1]+","+pixels[pixels.Length-1]+","+pixels[417*350*4+3]+" background alpha: "+pixels[(417*8+210)*4+3]+" content desired: "+F<StackPanel>("panel").DesiredSize.Height+" allocated: "+F<StackPanel>("panel").RenderSize.Height);
timer.Stop();w.Close();}};timer.Start();if(test)app.Dispatcher.BeginInvoke(new Action(()=>{Toggle();Updates();}));app.Run();if(capture!=null)capture.StopRecording();Environment.Exit(0);
}
[STAThread]static void Main(string[] args){bool fresh;using(var mutex=new System.Threading.Mutex(true,"Local\\PulseWidgetShifu"+(Array.IndexOf(args,"--test")>=0?"Test":"")+"",out fresh)){if(fresh)new Pulse().Run(args.Length>0);}}
}
















partial class Pulse{
double zoom=1,rate=1;
string manual="#E6B5C5",cover;
int viz,glass,sleep;
DateTime deadline,volEnd;
string[] sliders={"zoom","round","speed","alpha"},checks={"auto","hide","gpu","temp","lyrics"};
List<string> themes=new List<string>();
double V(string n){return F<Slider>(n).Value;}
string StyleData(){return string.Join("|",manual,viz,glass,V("zoom"),V("round"),V("speed"),V("alpha"),On("auto"));}
bool loading;
void LoadStyle(string row){
loading=true;try{var a=row.Split('|');manual=a[0];viz=int.Parse(a[1]);glass=int.Parse(a[2]);for(int i=0;i<4;i++)F<Slider>(sliders[i]).Value=int.Parse(a[i+3]);F<CheckBox>("auto").IsChecked=bool.Parse(a[7]);F<TextBox>("hex").Text=manual;}finally{loading=false;}}
void ListStyles(){
var list=F<StackPanel>("saved");list.Children.Clear();
foreach(string entry in themes.ToArray()){
var row=new DockPanel();var del=new Button{Content="×",ToolTip="Удалить оформление"};DockPanel.SetDock(del,Dock.Right);row.Children.Add(del);
var b=new Button{Content=entry.Split('|')[0]+"   ·   "+entry.Split('|')[3]+"%",Margin=new Thickness(0,1,4,1)};row.Children.Add(b);list.Children.Add(row);
del.Click+=(o,e)=>{themes.Remove(entry);ListStyles();Paint(true);};
b.Click+=(o,e)=>{LoadStyle(entry);Paint(true);Layout();Glass();};}}
void ResetPrefs(){
index=0;pinned=false;sleep=0;
foreach(var n in checks)F<CheckBox>(n).IsChecked=n=="hide";
F<CheckBox>("c").IsChecked=F<CheckBox>("r").IsChecked=true;
LoadStyle("#E6B5C5|0|0|100|5|100|15|False");
ClearLines();Paint(true);Glass();Layout();w.Topmost=false;
F<Button>("sleep").Content="Таймер сна · выключен";
F<Button>("cancelSleep").Visibility=Visibility.Collapsed;
F<ScrollViewer>("prefs").ScrollToTop();
}
string TaskName {get{return "Pulse-"+Environment.UserName;}}
dynamic Scheduler(){
 dynamic service=Activator.CreateInstance(Type.GetTypeFromProgID("Schedule.Service",true));
 service.Connect();
 return service;
}
bool StartupEnabled(){
 try{
 dynamic job=Scheduler().GetFolder("\\").GetTask(TaskName);
 return job.Enabled && string.Equals((string)job.Definition.Actions.Item(1).Path,
 System.Reflection.Assembly.GetExecutingAssembly().Location,StringComparison.OrdinalIgnoreCase);
 }catch{return false;}
}
void SetWindowsStartup(bool enabled){
 dynamic service=Scheduler(),folder=service.GetFolder("\\");
 if(!enabled){if(StartupEnabled())folder.DeleteTask(TaskName,0);return;}
 string user=System.Security.Principal.WindowsIdentity.GetCurrent().Name;
 string exe=System.Reflection.Assembly.GetExecutingAssembly().Location;
 dynamic job=service.NewTask(0);
 job.Principal.UserId=user;
 job.Principal.LogonType=3;
 job.Settings.DisallowStartIfOnBatteries=false;
 job.Settings.StopIfGoingOnBatteries=false;
 job.Settings.ExecutionTimeLimit="PT0S";
 dynamic trigger=job.Triggers.Create(9);
 trigger.UserId=user;
 trigger.Delay="PT10S";
 dynamic action=job.Actions.Create(0);
 action.Path=exe;
 action.WorkingDirectory=Path.GetDirectoryName(exe);
 folder.RegisterTaskDefinition(TaskName,job,6,user,null,3,null);
}

void SetupWindowsStartup()
{
    var checkbox = F<CheckBox>("startup");
    checkbox.IsChecked = StartupEnabled();
    checkbox.Click += (sender, args) =>
    {
        try
        {
            SetWindowsStartup(checkbox.IsChecked == true);
            checkbox.ToolTip = null;
        }
        catch
        {
            checkbox.IsChecked = StartupEnabled();
            checkbox.ToolTip = "Не удалось изменить автозапуск";
        }
    };
}

void Init2(){SetupWindowsStartup();F<StackPanel>("lines").MouseLeftButtonUp+=(o,e)=>{if(lrc.Count==0){ClearLines();Fetch(F<TextBlock>("song").Text,F<TextBlock>("artist").Text);}};
manual=palette[index];F<TextBox>("hex").Text=manual;F<CheckBox>("hide").IsChecked=true;
if(!test)try{var rows=File.ReadAllLines(path+".2");LoadStyle(rows[0]);for(int i=1;i<5;i++)F<CheckBox>(checks[i]).IsChecked=bool.Parse(rows[i]);themes.AddRange(rows.Skip(5));}catch{}
ListStyles();
F<Button>("save").Click+=(o,e)=>{if(!themes.Contains(StyleData()))themes.Add(StyleData());ListStyles();Paint(true);};
F<Button>("apply").Click+=(o,e)=>{var box=F<TextBox>("hex");try{var str=box.Text.Trim().TrimStart('#');if(!Regex.IsMatch(str,"^[a-fA-F0-9]{6}$")){var rgb=Regex.Split(str,"[, ]+").Select(byte.Parse).ToArray();if(rgb.Length!=3)throw new Exception();str=BitConverter.ToString(rgb).Replace("-","");}manual=box.Text="#"+str;F<CheckBox>("auto").IsChecked=false;Paint(true);}catch{box.Text=manual;box.SelectAll();}};
foreach(var n in checks)F<CheckBox>(n).Click+=(o,e)=>{Paint(true);if(n=="lyrics"){ClearLines();if(On(n))Fetch(F<TextBlock>("song").Text,F<TextBlock>("artist").Text);}};
foreach(var n in sliders.Take(3))F<Slider>(n).ValueChanged+=(o,e)=>{if(!loading){Paint(true);Layout();}};
F<Button>("viz").Click+=(o,e)=>{viz=(viz+1)%3;Paint(true);};
F<Button>("glass").Click+=(o,e)=>{glass=(glass+1)%3;Paint(true);Glass();};
F<Button>("cancelSleep").Click+=(o,e)=>{sleep=0;Clock();};F<Button>("sleep").Click+=(o,e)=>{sleep=(sleep+1)%6;deadline=DateTime.Now.AddMinutes(new[]{0,15,30,45,60,90}[sleep]);Clock();};
F<Button>("updates").Click+=(o,e)=>{if(newer)System.Diagnostics.Process.Start("https://github.com/Egor110110/Pulse/releases");else Updates();};
w.PreviewMouseWheel+=(o,e)=>{if(prefs)return;e.Handled=true;try{using(var devices=new MMDeviceEnumerator())using(var device=devices.GetDefaultAudioEndpoint(DataFlow.Render,Role.Multimedia)){var vol=device.AudioEndpointVolume;vol.MasterVolumeLevelScalar=Math.Max(0f,Math.Min(1f,vol.MasterVolumeLevelScalar+.02f*Math.Sign(e.Delta)));volEnd=DateTime.Now.AddSeconds(1.5);F<TextBlock>("artist").Text="Громкость "+Math.Round(vol.MasterVolumeLevelScalar*100)+"%";}}catch{}};
var timer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(250)};timer.Tick+=(o,e)=>Clock();if(!test){timer.Start();w.Dispatcher.BeginInvoke(DispatcherPriority.Background,new Action(Updates));}
}
void Extras(bool save){
zoom=V("zoom")/100;rate=V("speed")/100;
var card=F<Border>("card");card.LayoutTransform=new ScaleTransform(zoom,zoom);card.CornerRadius=new CornerRadius(V("round"));
if(glass==2){var g=(LinearGradientBrush)card.Background;g.GradientStops.Insert(0,new GradientStop(Color.FromArgb(130,205,210,224),0));g.GradientStops[1].Offset=.25;card.BorderBrush=Brushes.LightGray;}
F<TextBlock>("zoomText").Text="Размер   "+V("zoom")+"%";F<TextBlock>("roundText").Text="Скругление   "+V("round");F<TextBlock>("speedText").Text="Скорость анимации   "+V("speed")+"%";
F<Button>("viz").Content="Звук · "+new[]{"Столбики","Точки","Волна"}[viz];F<Button>("glass").Content=new[]{"Стекло · выкл.","Матовое стекло","Стекло с бликом"}[glass];
F<StackPanel>("lines").Visibility=On("lyrics")?Visibility.Visible:Visibility.Collapsed;
F<TextBlock>("sensors").Visibility=On("gpu")||On("temp")?Visibility.Visible:Visibility.Collapsed;
if(save&&!test)try{File.WriteAllLines(path+".2",new[]{StyleData()}.Concat(checks.Skip(1).Select(n=>On(n).ToString())).Concat(themes));}catch{}
}
void Visualize(){
var wave=F<System.Windows.Shapes.Polyline>("wave");wave.Visibility=viz==2?Visibility.Visible:Visibility.Collapsed;F<StackPanel>("bars").Visibility=viz==2?Visibility.Collapsed:Visibility.Visible;
if(viz==2){var pts=new PointCollection();for(int i=0;i<=36;i++)pts.Add(new Point(i,13+Math.Sin(i*Math.PI/6)*levels[Math.Min(5,i/6)]*12));wave.Points=pts;}
for(int i=0;i<6;i++){bars[i].RenderTransform=viz==1?new TranslateTransform(0,8-18*levels[i]):Transform.Identity;}}
void Cover(BitmapSource src){
var bmp=new FormatConvertedBitmap(src,PixelFormats.Bgra32,null,0);if(bmp.PixelHeight>4096)return;var bytes=new byte[bmp.PixelWidth*bmp.PixelHeight*4];bmp.CopyPixels(bytes,bmp.PixelWidth*4,0);
double r=0,g=0,b=0,sum=0;
for(int i=0;i<bytes.Length;i+=4){double k=1+Math.Abs(bytes[i]-bytes[i+1])+Math.Abs(bytes[i+2]-bytes[i+1]);r+=k*bytes[i+2];g+=k*bytes[i+1];b+=k*bytes[i];sum+=k;}
cover=string.Format("#{0:X2}{1:X2}{2:X2}",(int)(95+.62*r/sum),(int)(95+.62*g/sum),(int)(95+.62*b/sum));if(On("auto"))Paint(false);}
[DllImport("user32.dll")]static extern IntPtr GetShellWindow();
[DllImport("user32.dll")]static extern int GetClassName(IntPtr h,System.Text.StringBuilder s,int n);
bool Full(){var h=GetForegroundWindow();R box;if(h==hwnd||h==GetShellWindow()||!GetWindowRect(h,out box))return false;var b=System.Windows.Forms.Screen.PrimaryScreen.Bounds;if(box.x!=0||box.y!=0||box.right!=b.Width||box.bottom!=b.Height)return false;var sb=new System.Text.StringBuilder(128);GetClassName(h,sb,128);return !menuActive&&!Regex.IsMatch(sb.ToString(),"WorkerW|Progman|Shell_TrayWnd|Windows.UI.Core");}
struct D{public int id;public IntPtr ptr;public int size;}
[DllImport("user32.dll")]static extern int SetWindowCompositionAttribute(IntPtr h,ref D d);
void Glass(){if(hwnd==IntPtr.Zero)return;var d=new D{id=19,ptr=Marshal.AllocHGlobal(16),size=16};try{Marshal.Copy(new[]{glass==0?0:4,0,0x40251E28,0},0,d.ptr,4);int result=SetWindowCompositionAttribute(hwnd,ref d);if(test)Console.WriteLine("glass "+result);}finally{Marshal.FreeHGlobal(d.ptr);}}

DateTime nextSensor,nextUpdate=DateTime.MaxValue;
bool reading,newer,checking;
async void Sensors(){
if(reading||!open||prefs||!(On("gpu")||On("temp")))return;
reading=true;bool gpu=On("gpu"),temp=On("temp");
try{string result=await Task.Run(()=>{
var labels=new List<string>();
if(gpu)try{var sums=new Dictionary<string,double>();using(var q=new ManagementObjectSearcher("SELECT Name,UtilizationPercentage FROM Win32_PerfFormattedData_GPUPerformanceCounters_GPUEngine"))using(var rows=q.Get()){foreach(ManagementObject row in rows){string id=Regex.Replace((string)row["Name"],"^pid_[0-9]+_","");if(!sums.ContainsKey(id))sums[id]=0;sums[id]+=Convert.ToDouble(row["UtilizationPercentage"]);}}labels.Add("ГП "+(sums.Count==0?"—":Math.Min(100,sums.Values.Max())+"%"));}catch{labels.Add("ГП —");}
if(temp){foreach(string part in new[]{"cpu","gpu"}){double peak=0;try{using(var q=new ManagementObjectSearcher(@"root\LibreHardwareMonitor","SELECT * FROM Sensor WHERE SensorType='Temperature'"))using(var rows=q.Get())foreach(ManagementObject row in rows)if(row["Identifier"].ToString().Contains(part))peak=Math.Max(peak,Convert.ToDouble(row["Value"]));}catch{}labels.Add((part=="cpu"?"ЦП ":"ГП ")+(peak>0?Math.Round(peak)+"°":"—"));}}
return string.Join("    ",labels);});F<TextBlock>("sensors").Text=result;F<TextBlock>("sensors").ToolTip="Температуры доступны при работе LibreHardwareMonitor с WMI";}finally{reading=false;}}
class Client:System.Net.WebClient{
protected override System.Net.WebRequest GetWebRequest(Uri uri){var req=base.GetWebRequest(uri);req.Timeout=9000;return req;}
}
async Task<string> Get(string url){using(var client=new Client()){client.Encoding=System.Text.Encoding.UTF8;client.Headers["User-Agent"]="Pulse/2.0 (github.com/Egor110110/Pulse)";return await Task.Run(()=>client.DownloadString(url));}}
async void Updates(){
if(checking)return;checking=true;nextUpdate=DateTime.Now.AddHours(12);
var button=F<Button>("updates");try{var data=new JavaScriptSerializer().Deserialize<Dictionary<string,object>>(await Get("https://api.github.com/repos/Egor110110/Pulse/releases/latest"));
string tag=data["tag_name"].ToString().TrimStart('v','V');Version v;newer=Version.TryParse(tag.Contains(".")?tag:tag+".0",out v)&&v>new Version(2,0,0,0);
button.Content=newer?"Доступно обновление "+tag:"Pulse 2.0 · актуальная версия";F<System.Windows.Shapes.Ellipse>("dot").Visibility=newer?Visibility.Visible:Visibility.Collapsed;
}catch(Exception ex){if(test)Console.WriteLine(ex.Message);button.Content=ex.GetBaseException().Message.Contains("404")?"Pulse 2.0 · релизов пока нет":"Повторить проверку обновлений";}finally{checking=false;}}
const double LyricsLeadSeconds=0.5;
DateTime syncTime;double syncRate;int generation;SortedList<double,string> lrc=new SortedList<double,string>();
void ClearLines(){generation++;lrc.Clear();F<TextBlock>("line").Text="Нет текста";F<TextBlock>("after").Text="";}
double Stamp(string value){
 if(value.EndsWith("ms"))return double.Parse(value.TrimEnd('m','s'),System.Globalization.CultureInfo.InvariantCulture)/1000;
 double t=0;
 foreach(var part in value.TrimEnd('s').Split(':'))t=t*60+double.Parse(part,System.Globalization.CultureInfo.InvariantCulture);
 return t;
}
SortedList<double,string> ParseLyrics(string json,bool backup){
 var rows=new SortedList<double,string>();
 var obj=new JavaScriptSerializer().Deserialize<Dictionary<string,object>>(json);
 object raw;if(obj==null||!obj.TryGetValue(backup?"ttml":"syncedLyrics",out raw)||string.IsNullOrWhiteSpace(raw as string))return rows;
 if(backup){
 var doc=new System.Xml.XmlDocument{XmlResolver=null,PreserveWhitespace=true};
 using(var reader=System.Xml.XmlReader.Create(new StringReader((string)raw),new System.Xml.XmlReaderSettings{DtdProcessing=System.Xml.DtdProcessing.Prohibit,XmlResolver=null,MaxCharactersInDocument=2000000}))doc.Load(reader);
 foreach(System.Xml.XmlElement p in doc.SelectNodes("//*[local-name()='p' and @begin]")){
 string body=Regex.Replace(p.InnerText.Trim(),@"\s+"," ");
 if(body.Length>0)rows[Stamp(p.GetAttribute("begin"))]=body;
 }
 }else{
 foreach(Match m in Regex.Matches((string)raw,@"\[(\d+):(\d+(?:\.\d+)?)\]([^\r\n]*)"))rows[Stamp(m.Groups[1].Value+":"+m.Groups[2].Value)]=m.Groups[3].Value.Trim();
 }
 return rows;
}
string matchedKey,matchedArtist,matchedTitle;
string Canon(string s){return Regex.Replace(s.ToLowerInvariant(),@"[^\p{L}\p{N}]","");}
string CleanTitle(string s){
return Regex.Replace(Regex.Replace(s,@"(?i)[\[(](?:official |music )?(?:audio|video|music video|lyrics?|lyric video|hd|hq)[\])]",""),@"\s+"," ").Trim();
}
string ResolveTrack(string json,string title,string artist,double seconds){
var js=new JavaScriptSerializer();
var candidates=js.Deserialize<Dictionary<string,object>[]>(json);
double best=double.MaxValue;Dictionary<string,object> pick=null;
string q=Canon(CleanTitle(title));
foreach(var entry in candidates){
if(!entry.ContainsKey("syncedLyrics")||string.IsNullOrWhiteSpace(entry["syncedLyrics"] as string))continue;
string a=Canon((string)entry["artistName"]),t=Canon(CleanTitle((string)entry["trackName"]));
if(a.Length==0||t.Length==0)continue;
bool pair=q==a+t||q==t+a;
if(!pair&&!(q==t&&Canon(artist)==a))continue;
double delta=seconds>1&&entry["duration"]!=null?Math.Abs(Convert.ToDouble(entry["duration"])-seconds):0;
if(delta>Math.Max(30,seconds*.18))continue;
double score=delta+(pair?0:1);
if(score<best){best=score;pick=entry;}
}
if(pick==null)return "{}";
matchedKey=key;matchedArtist=(string)pick["artistName"];matchedTitle=(string)pick["trackName"];
return js.Serialize(pick);
}

async void Fetch(string title,string artist){
 if(test&&title!="AC DC   Highway To Hell")return;
 if(!On("lyrics"))return;
 int seq=++generation;var line=F<TextBlock>("line");
 line.ToolTip=null;
 title=CleanTitle(title??"").TrimStart('#',' ');
artist=(artist??"").Trim();
var parts=Regex.Split(title,@"\s+[-–—]\s+",RegexOptions.None);
if(parts.Length==2 && Canon(parts[0])!=Canon(artist) && Canon(parts[1])==Canon(artist)){
 title=parts[0];
}else if(parts.Length==2){
 artist=parts[0];title=parts[1];
}
if(string.IsNullOrWhiteSpace(title)||string.IsNullOrWhiteSpace(artist)){line.Text="Не хватает данных о треке";return;}
 string a=Uri.EscapeDataString(artist.Trim()),t=Uri.EscapeDataString(title.Trim());
 double seconds=test?188:F<Slider>("seek").Maximum;string[] urls={"https://lrclib.net/api/get?artist_name="+a+"&track_name="+t,"https://lrclib.net/api/search?q="+Uri.EscapeDataString(CleanTitle(title)),"https://api.betterlyrics.org/getLyrics?s="+t+"&a="+a};
 string[] names=Regex.Split(artist,@"(?i)\s+(?:x|×|feat\.?|ft\.?|&|и)\s+|,\s+");
if(names.Length>1){
 var list=urls.ToList();
 foreach(string name in names.Take(3)){
 if(name.Trim().Length>0)list.Insert(list.Count-1,"https://lrclib.net/api/search?q="+Uri.EscapeDataString(name.Trim()+" "+title));
 }
 urls=list.ToArray();
}
bool failed=false;
 for(int i=0;i<urls.Length;i++){
 line.Text=i==0?"Ищу текст…":i<urls.Length-1?"Проверяю название…":"Проверяю Better Lyrics…";
 try{
 string json=await Get(urls[i]);if(seq!=generation)return;
 bool last=i==urls.Length-1;
 if(i>0&&!last){
 string queryArtist=i==1?artist:names[i-2];
 json=ResolveTrack(json,title,queryArtist,seconds);
 if(i>1&&json!="{}")matchedArtist=artist;
 }
 var rows=ParseLyrics(json,last);
 if(rows.Values.Any(x=>x.Length>0)){
 lrc=rows;line.Text="♫";line.ToolTip=i==0?"LRCLIB":i<urls.Length-1?"LRCLIB · "+matchedArtist+" — "+matchedTitle:"Better Lyrics";
 if(test)Console.WriteLine("Source "+line.ToolTip+" count "+rows.Count);return;
 }
 }catch(Exception ex){
 if(seq!=generation)return;
 var error=ex.GetBaseException() as System.Net.WebException;
 var response=error==null?null:error.Response as System.Net.HttpWebResponse;
 if(response==null||response.StatusCode!=System.Net.HttpStatusCode.NotFound)failed=true;
 if(response!=null)response.Dispose();
 }
 }
 line.Text=failed?"Не удалось проверить оба источника":"Нет текста с таймкодами";
 F<TextBlock>("after").Text="Нажмите, чтобы повторить";
}


async void Clock(){
var now=DateTime.Now;
if(now>=nextUpdate)Updates();
if(now>=nextSensor){nextSensor=now.AddSeconds(3);Sensors();}
if(lrc.Count>0){int i=0;while(i<lrc.Count&&lrc.Keys[i]<=F<Slider>("seek").Value+LyricsLeadSeconds+(drag?0:Math.Min(1.2,(DateTime.UtcNow-syncTime).TotalSeconds)*syncRate))i++;
var line=F<TextBlock>("line");string current=i==0?"♫":lrc.Values[i-1];if(line.Text!=current){line.Text=current;Slide(line,4);}F<TextBlock>("after").Text=i<lrc.Count?lrc.Values[i]:"";}
var b=F<Button>("sleep");F<Button>("cancelSleep").Visibility=sleep==0?Visibility.Collapsed:Visibility.Visible;if(sleep==0){b.Content="Таймер сна · выключен";return;}
b.Content="Пауза через "+Time((deadline-now).TotalSeconds)+" · сменить";
if(now>=deadline){sleep=0;try{var active=manager.GetCurrentSession();if(active!=null)await active.TryPauseAsync();}catch{}}}
}


















