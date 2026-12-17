using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
namespace LumaTimer;
internal sealed class WindowIconService : IDisposable
{
    private Icon? small,large;
    private IntPtr hwnd;
    [DllImport("user32.dll")] private static extern uint GetDpiForWindow(IntPtr hwnd);
    [DllImport("user32.dll")] private static extern int GetSystemMetricsForDpi(int index,uint dpi);
    [DllImport("user32.dll")] private static extern IntPtr SendMessageW(IntPtr hwnd,uint message,IntPtr wparam,IntPtr lparam);
    private static Icon LoadFrame(int width,int height)
    {
        using var stream=Application.GetResourceStream(new Uri("pack://application:,,,/Assets/Luma.ico")).Stream;
        return new Icon(stream,width,height);
    }
    public void Apply(Window window)
    {
        hwnd=new WindowInteropHelper(window).Handle;if(hwnd==IntPtr.Zero)return;
        uint dpi=GetDpiForWindow(hwnd);if(dpi==0)dpi=96;
        int sw=GetSystemMetricsForDpi(49,dpi),sh=GetSystemMetricsForDpi(50,dpi);
        int lw=GetSystemMetricsForDpi(11,dpi),lh=GetSystemMetricsForDpi(12,dpi);
        var nextSmall=LoadFrame(Math.Max(16,sw),Math.Max(16,sh));var nextLarge=LoadFrame(Math.Max(32,lw),Math.Max(32,lh));
        SendMessageW(hwnd,0x0080,IntPtr.Zero,nextSmall.Handle);
        SendMessageW(hwnd,0x0080,new IntPtr(1),nextLarge.Handle);
        small?.Dispose();large?.Dispose();small=nextSmall;large=nextLarge;
    }
    public bool IsApplied=>hwnd!=IntPtr.Zero&&small!=null&&large!=null&&SendMessageW(hwnd,0x007f,IntPtr.Zero,IntPtr.Zero)==small.Handle&&SendMessageW(hwnd,0x007f,new IntPtr(1),IntPtr.Zero)==large.Handle;
    public void Dispose(){small?.Dispose();large?.Dispose();small=large=null;}
}