using System;
using System.ComponentModel;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using Microsoft.Win32;
using Forms = System.Windows.Forms;
namespace LumaTimer;
public partial class MainWindow : Window
{
    private readonly TimerSettings settings; private readonly bool isSmokeTest;
    private readonly CountdownTimer timer;
    private readonly DispatcherTimer ticker, saveDebounce;
    private NotificationService? notification; private NativeGlassHost? glassHost; private readonly WindowIconService windowIcons=new();
    private bool quitting, initialized;
    private bool editing;
    private string lastTrayText="", lastDisplay=""; private bool? lastRunning; private bool shapeApplied;private readonly ScaleTransform progressScale=new(1,1);
    public MainWindow(bool smokeTest = false)
    {
        isSmokeTest=smokeTest; settings=smokeTest?new TimerSettings():SettingsStore.Load();
        WindowMaterial.ApplyPalette(this, WindowMaterial.IsDark, false);
        InitializeComponent();ProgressFill.RenderTransform=progressScale;
        timer = new CountdownTimer(TimeSpan.FromSeconds(settings.DurationSeconds));
        Topmost=settings.AlwaysOnTop;
        ticker=new DispatcherTimer(DispatcherPriority.Background){Interval=TimeSpan.FromMilliseconds(80)};
        ticker.Tick+=(_,_)=>Refresh();
        saveDebounce=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(500)};
        saveDebounce.Tick+=(_,_)=>{saveDebounce.Stop(); Save();};
        SourceInitialized+=(_,_)=>{try{glassHost=new NativeGlassHost(this);}catch{glassHost=null;}Theme();};
        Loaded+=(_,_)=>{
            RestorePosition(); shapeApplied=WindowShape.Apply(this,Shell); initialized=true; Theme(); windowIcons.Apply(this);
            try { notification=new NotificationService(()=>Dispatcher.Invoke(ShowTimer),()=>Dispatcher.Invoke(Toggle),()=>Dispatcher.Invoke(Restart),()=>Dispatcher.Invoke(Quit), ()=>Dispatcher.Invoke(()=>SetTopmost(!settings.AlwaysOnTop)),()=>Dispatcher.Invoke(()=>SetBell(!settings.BellEnabled)),settings.AlwaysOnTop,settings.BellEnabled); }
            catch { notification=null; }
            ticker.Start(); Refresh();
        };
        DpiChanged+=(_,_)=>Dispatcher.BeginInvoke(new Action(()=>{shapeApplied=WindowShape.Apply(this,Shell);glassHost?.Sync(this);windowIcons.Apply(this);}));
        Activated+=(_,_)=>glassHost?.Sync(this); IsVisibleChanged+=(_,_)=>glassHost?.Sync(this); StateChanged+=(_,_)=>glassHost?.Sync(this);
        LocationChanged+=(_,_)=>{ glassHost?.Sync(this); if(initialized) {saveDebounce.Stop();saveDebounce.Start();} };
        SystemEvents.UserPreferenceChanged+=PreferenceChanged;
        Closing+=OnClosing; Closed+=(_,_)=>{ticker.Stop();saveDebounce.Stop();SystemEvents.UserPreferenceChanged-=PreferenceChanged;notification?.Dispose();glassHost?.Dispose();windowIcons.Dispose();};
    }
    private void PreferenceChanged(object? sender,UserPreferenceChangedEventArgs e) => Dispatcher.BeginInvoke(new Action(Theme));
    private void Theme() { bool dark=WindowMaterial.IsDark; bool glass=glassHost?.Apply(dark,WindowMaterial.TransparencyEnabled,settings.AcrylicFrosting)??false; WindowMaterial.ApplyPalette(this,dark,glass);glassHost?.Sync(this); }
    private void RestorePosition()
    {
        var screen=SystemParameters.WorkArea; Left=settings.Left??(screen.Right-Width-24); Top=settings.Top??(screen.Top+24);
        var dpi=VisualTreeHelper.GetDpi(this); var rect = new System.Drawing.Rectangle((int)(Left*dpi.DpiScaleX),(int)(Top*dpi.DpiScaleY),(int)(Width*dpi.DpiScaleX),(int)(Height*dpi.DpiScaleY));
        if(!Forms.Screen.AllScreens.Any(s=>System.Drawing.Rectangle.Intersect(s.WorkingArea,rect).Width >= 80 && System.Drawing.Rectangle.Intersect(s.WorkingArea,rect).Height>=45)) { Left=screen.Right-Width-24; Top=screen.Top+24; }
    }
    private void Save() { if(isSmokeTest)return; settings.Left=Left; settings.Top=Top; SettingsStore.Save(settings); }
    private void Refresh()
    {
        if(timer.CheckCompletion()) {
            notification?.Complete(settings.BellEnabled);
            if(notification==null && settings.BellEnabled) System.Media.SystemSounds.Asterisk.Play();
            Pulse(); 
        }
        string display=timer.Display;
        if(display!=lastDisplay){Countdown.Text=display;lastDisplay=display;}
        if(lastRunning!=timer.Running)
        {
            bool animate=lastRunning.HasValue;
            lastRunning=timer.Running;StartText.Text=timer.Running?"Pause":"Start";
            PlayIcon.Data=Geometry.Parse(timer.Running?"M2,1 H5 V11 H2 Z M8,1 H11 V11 H8 Z":"M3,1 L11,6 L3,11 Z");
            StartButton.ToolTip=timer.Running?"Pause countdown":"Start countdown";
            if(animate) EnterMotion(StartLabel,.68,3,160);
        }
        if(timer.Running) MotionButton.Animate(progressScale,ScaleTransform.ScaleXProperty,timer.Fraction,SystemParameters.ClientAreaAnimation?95:0);
        else {progressScale.BeginAnimation(ScaleTransform.ScaleXProperty,null);progressScale.ScaleX=timer.Fraction;}
        Countdown.SetResourceReference(TextBlock.ForegroundProperty,timer.Finished?"Accent":"Ink");
        string trayText=timer.Display+(timer.Running?" running":timer.Finished?" complete":" paused");
        if(lastTrayText!=trayText) {notification?.Update(trayText,timer.Running);lastTrayText=trayText;}
    }
    private void Toggle() { if(editing) return; Refresh(); if(timer.Running)timer.Pause();else timer.Start(); Refresh(); }
    private void Restart() { timer.Restart(); Refresh(); Pulse(); }
    private void Pulse()
    {
        if(!SystemParameters.ClientAreaAnimation)return;
        var scale=new ScaleTransform(.97,.97);Countdown.RenderTransformOrigin=new Point(.5,.5);Countdown.RenderTransform=scale;
        MotionButton.Animate(scale,ScaleTransform.ScaleXProperty,1,260);MotionButton.Animate(scale,ScaleTransform.ScaleYProperty,1,260);
        Countdown.Opacity=.76;MotionButton.Animate(Countdown,OpacityProperty,1,260);
    }
    private void EnterMotion(FrameworkElement element,double fromOpacity,double travel,int ms)
    {
        if(!SystemParameters.ClientAreaAnimation)return;
        element.BeginAnimation(OpacityProperty,null);element.Opacity=fromOpacity;
        var transform=new TranslateTransform(0,travel);element.RenderTransform=transform;
        MotionButton.Animate(element,OpacityProperty,1,ms);MotionButton.Animate(transform,TranslateTransform.YProperty,0,ms);
    }
    private void Fade(FrameworkElement element)=>EnterMotion(element,.30,4,210);
    private void StartClick(object sender,RoutedEventArgs e)=>Toggle();
    private void RestartClick(object sender,RoutedEventArgs e)=>Restart();
    private static bool IsInteractive(DependencyObject? element)
    {
        while(element!=null)
        {
            if(element is System.Windows.Controls.Primitives.ButtonBase or System.Windows.Controls.Primitives.TextBoxBase) return true;
            element=element is Visual or System.Windows.Media.Media3D.Visual3D ? VisualTreeHelper.GetParent(element) : LogicalTreeHelper.GetParent(element);
        }
        return false;
    }
    private void DragSurface(object sender,MouseButtonEventArgs e)
    {
        if(e.LeftButton==MouseButtonState.Pressed && !IsInteractive(e.OriginalSource as DependencyObject))
        { e.Handled=true; try {DragMove();}catch(InvalidOperationException){} }
    }
    private void EditClick(object sender,RoutedEventArgs e)
    {
        editing=true; var duration=(int)timer.Duration.TotalSeconds;
        MinuteInput.Text=(duration/60).ToString("00");SecondInput.Text=(duration%60).ToString("00");
        EditError.Text="0–99 min • 0–59 sec"; TimerPanel.Visibility=Visibility.Collapsed;EditPanel.Visibility=Visibility.Visible;Fade(EditPanel);MinuteInput.Focus();MinuteInput.SelectAll();
    }
    private void DigitsOnly(object sender,TextCompositionEventArgs e)=>e.Handled=e.Text.Any(c=>c<'0'||c>'9');
    private void CancelEdit(object sender,RoutedEventArgs e)=>CloseEditor();
    private void CloseEditor() { editing=false;EditPanel.Visibility=Visibility.Collapsed;TimerPanel.Visibility=Visibility.Visible;Fade(TimerPanel);Refresh(); }
    private void ConfirmEdit(object sender,RoutedEventArgs e)
    {
        if(!int.TryParse(MinuteInput.Text,out int min)||!int.TryParse(SecondInput.Text,out int sec)||min<0||min>99||sec<0||sec>59||min+sec==0) {EditError.Text="Enter a valid nonzero time";return;}
        settings.DurationSeconds=min*60+sec;timer.Configure(TimeSpan.FromSeconds(settings.DurationSeconds));Save();CloseEditor();
    }
    private void OpenPresets(object sender,RoutedEventArgs e)
    {
        var menu=CreateMenu();foreach(int minutes in new[]{5,10,15,25,30,45,60}) {var item=new MenuItem{Header=$"{minutes} minutes"};item.Click+=(_,_)=>{MinuteInput.Text=minutes.ToString("00");SecondInput.Text="00";EditError.Text="0–99 min • 0–59 sec";};menu.Items.Add(item);}
        menu.PlacementTarget=(Button)sender;menu.IsOpen=true;
    }
    private ContextMenu CreateMenu()
    {
        var menu=new ContextMenu { Background=(Brush)FindResource("MenuSurface"), Foreground=(Brush)FindResource("Ink"), BorderBrush=(Brush)FindResource("ControlEdge"), BorderThickness=new Thickness(1), Padding=new Thickness(5), FontFamily=FontFamily, FontSize=12 };
        foreach(var key in new[]{"Ink","Muted","Hover","Accent","MenuSurface"}) menu.Resources[key]=FindResource(key);
        menu.ItemContainerStyle=(Style)FindResource("MenuEntry");return menu;
    }
    private void OpenSettings(object sender,MouseButtonEventArgs e)
    {
        if(editing && IsInteractive(e.OriginalSource as DependencyObject))return; e.Handled=true; ShowSettingsMenu();
    }
    private void ShowSettingsMenu(){var menu=CreateMenu();var pin=new MenuItem{Header="Always on top",IsCheckable=true,IsChecked=settings.AlwaysOnTop};pin.Click+=(_,_)=>{SetTopmost(pin.IsChecked);};menu.Items.Add(pin);
        var sound=new MenuItem{Header="Bell sound",IsCheckable=true,IsChecked=settings.BellEnabled};sound.Click+=(_,_)=>{SetBell(sound.IsChecked);};menu.Items.Add(sound);
        var frost=new MenuItem{Header="Heavy frosted blur",IsCheckable=true,IsChecked=settings.AcrylicFrosting};frost.Click+=(_,_)=>{settings.AcrylicFrosting=frost.IsChecked;Theme();Save();};menu.Items.Add(frost);
        menu.Items.Add(new Separator());var hide=new MenuItem{Header="Hide to tray"};hide.Click+=(_,_)=>HideTimer();menu.Items.Add(hide);var exit=new MenuItem{Header="Exit timer"};exit.Click+=(_,_)=>Quit();menu.Items.Add(exit);
        menu.PlacementTarget=Shell;menu.Placement=System.Windows.Controls.Primitives.PlacementMode.MousePoint;menu.IsOpen=true;
    }
    private void OnKeyDown(object sender,KeyEventArgs e) { if(e.Key==Key.Apps || (e.Key==Key.F10 && Keyboard.Modifiers.HasFlag(ModifierKeys.Shift))){ShowSettingsMenu();e.Handled=true;return;} if(editing){if(e.Key==Key.Escape){CloseEditor();e.Handled=true;}else if(e.Key==Key.Enter){ConfirmEdit(sender,e);e.Handled=true;}}else if(e.Key==Key.Space && Keyboard.FocusedElement is not Button){Toggle();e.Handled=true;} }
    private void SetTopmost(bool value){settings.AlwaysOnTop=value;Topmost=value;glassHost?.Sync(this);notification?.UpdateSettings(value,settings.BellEnabled);Save();}
    private void SetBell(bool value){settings.BellEnabled=value;notification?.UpdateSettings(settings.AlwaysOnTop,value);Save();}
    private void MinimizeClick(object sender,RoutedEventArgs e){Save();WindowState=WindowState.Minimized;glassHost?.Sync(this);}
    private void HideTimer(){Save();if(notification!=null)Hide();else WindowState=WindowState.Minimized;}
    private void ShowTimer(){Show();WindowState=WindowState.Normal;Activate();}
    private void OnClosing(object? sender,CancelEventArgs e){ if(!quitting && notification!=null){e.Cancel=true;HideTimer();}else {Save();Dispatcher.BeginInvoke(new Action(()=>Application.Current.Shutdown()));} }
    private void Quit(){quitting=true;Close();}
    internal async System.Threading.Tasks.Task SmokeTest(string directory)
    {
        System.IO.Directory.CreateDirectory(directory);
        void Assert(bool value,string message){if(!value)throw new InvalidOperationException(message);System.IO.File.AppendAllText(System.IO.Path.Combine(directory,"smoke-test.txt"),"PASS "+message+Environment.NewLine);}
        void Capture(string file){
            UpdateLayout();
            var bitmap=new System.Windows.Media.Imaging.RenderTargetBitmap((int)Width,(int)Height,96,96,PixelFormats.Pbgra32);
            bitmap.Render(this);var encoder=new System.Windows.Media.Imaging.PngBitmapEncoder();encoder.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(bitmap));
            using var stream=System.IO.File.Create(System.IO.Path.Combine(directory,file));encoder.Save(stream);
        }
        WindowMaterial.ApplyPalette(this,false,false);Capture("light.png");WindowMaterial.ApplyPalette(this,true,false);Capture("dark.png");WindowMaterial.ApplyPalette(this,true,true);Capture("glass-overlay.png");
        Assert(ActualWidth==260 && ActualHeight==136,"compact window size");
        Assert(shapeApplied,"antialiased overlay corner clip applied");
        Assert(windowIcons.IsApplied,"DPI-specific small and large window icons installed");
        SetTopmost(false); Assert(!Topmost&&!settings.AlwaysOnTop,"pin toggle"); SetTopmost(true);
        SetBell(false); Assert(!settings.BellEnabled,"bell toggle"); SetBell(true);
        Assert(glassHost!=null,"native glass host created"); Theme(); Assert(!WindowMaterial.TransparencyEnabled || (glassHost!.MaterialAccepted && glassHost.IsVisible && glassHost.IsAligned()),"separate glass host accepted and aligned");
        Assert(!WindowMaterial.TransparencyEnabled || glassHost!.CustomComposition,"custom Gaussian blur initialized");
        settings.AcrylicFrosting=false;Theme();Assert(!WindowMaterial.TransparencyEnabled || glassHost!.MaterialAccepted,"alternate translucent blur accepted");settings.AcrylicFrosting=true;Theme();
        System.IO.File.AppendAllText(System.IO.Path.Combine(directory,"smoke-test.txt"),"Native Acrylic request accepted: "+(glassHost?.MaterialAccepted??false)+"; custom Gaussian blur: "+(glassHost?.CustomComposition??false)+"; HRESULT: "+(glassHost?.LastCompositionError.ToString("X8")??"unknown")+Environment.NewLine);
        EditClick(this,new RoutedEventArgs()); EditPanel.BeginAnimation(OpacityProperty,null); EditPanel.Opacity=1; EditPanel.RenderTransform=Transform.Identity; Capture("editor.png");
        MinuteInput.Text="00"; SecondInput.Text="02"; ConfirmEdit(this,new RoutedEventArgs());
        Assert(timer.Display=="00:02"&&!timer.Running,"duration editor confirmation");
        Toggle(); Assert(timer.Running,"Start button");
        MinimizeClick(MinimizeButton,new RoutedEventArgs());Assert(WindowState==WindowState.Minimized && timer.Running && !(glassHost?.IsVisible??false),"minimize keeps countdown running and hides glass");
        ShowTimer();Assert(WindowState==WindowState.Normal && timer.Running && (!WindowMaterial.TransparencyEnabled || glassHost!.IsVisible),"restore timer and glass");
        await System.Threading.Tasks.Task.Delay(420); Toggle(); var paused=timer.Remaining;
        await System.Threading.Tasks.Task.Delay(350); Assert(!timer.Running&&timer.Remaining==paused,"Pause preserves remaining");
        Restart(); Assert(timer.Display=="00:02"&&!timer.Running,"Restart restores duration and stops");
        Toggle(); await System.Threading.Tasks.Task.Delay(2400); Refresh();
        Assert(timer.Finished&&Countdown.Text=="00:00","completion state received");
        Assert(notification!=null,"native tray and bell service initialized");
        settings.DurationSeconds=1500; timer.Configure(TimeSpan.FromMinutes(25)); Save(); Refresh();
        Quit();
    }
}