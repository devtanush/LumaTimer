using System;
using System.IO;
using System.Media;
using System.Windows;
using Forms = System.Windows.Forms;
using System.Drawing;
namespace LumaTimer;
internal sealed class NotificationService : IDisposable
{
    private readonly Forms.NotifyIcon tray;
    private readonly Forms.ToolStripMenuItem toggle, pin, sound;
    private readonly SoundPlayer bell;
    private readonly Stream bellStream;
    private readonly Icon icon;
    public NotificationService(Action show, Action startPause, Action restart, Action quit, Action togglePin, Action toggleBell, bool pinned, bool bellEnabled)
    {
        using var iconStream = Application.GetResourceStream(new Uri("pack://application:,,,/Assets/Luma.ico")).Stream;
        using var originalIcon = new Icon(iconStream,Forms.SystemInformation.SmallIconSize); icon=(Icon)originalIcon.Clone();
        bellStream = Application.GetResourceStream(new Uri("pack://application:,,,/Assets/Bell.wav")).Stream; bell = new SoundPlayer(bellStream); bell.Load();
        var menu = new Forms.ContextMenuStrip();
        menu.Items.Add("Open timer",null,(_,_)=>show()); toggle=new Forms.ToolStripMenuItem("Start",null,(_,_)=>startPause()); menu.Items.Add(toggle);
        menu.Items.Add("Restart",null,(_,_)=>restart()); menu.Items.Add(new Forms.ToolStripSeparator()); pin=new Forms.ToolStripMenuItem("Always on top",null,(_,_)=>togglePin()){Checked=pinned}; sound=new Forms.ToolStripMenuItem("Bell sound",null,(_,_)=>toggleBell()){Checked=bellEnabled}; menu.Items.Add(pin);menu.Items.Add(sound);menu.Items.Add(new Forms.ToolStripSeparator()); menu.Items.Add("Exit Luma Timer",null,(_,_)=>quit());
        tray=new Forms.NotifyIcon { Icon=icon,Text="Luma Timer",ContextMenuStrip=menu,Visible=true };
        tray.MouseClick += (_,e)=> { if(e.Button==Forms.MouseButtons.Left) show(); }; tray.BalloonTipClicked+=(_,_)=>show();
    }
    public void Update(string text, bool running) { tray.Text = "Luma Timer • " + text; toggle.Text=running?"Pause":"Start"; }
    public void UpdateSettings(bool pinned, bool bellEnabled){pin.Checked=pinned;sound.Checked=bellEnabled;}
    public void Complete(bool sound)
    {
        if(sound) { try { bell.Play(); } catch { SystemSounds.Asterisk.Play(); } }
        tray.BalloonTipTitle="Timer finished"; tray.BalloonTipText="Your countdown is complete."; tray.BalloonTipIcon=Forms.ToolTipIcon.Info; tray.ShowBalloonTip(5000);
    }
    public void Dispose() { tray.Visible=false; tray.ContextMenuStrip?.Dispose(); tray.Dispose(); bell.Dispose(); bellStream.Dispose(); icon.Dispose(); }
}