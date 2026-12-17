using System;
using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
namespace LumaTimer;

/// <summary>Independent native acrylic surface behind the transparent WPF UI.</summary>
internal sealed class NativeGlassHost : IDisposable
{
    private const uint WS_POPUP=0x80000000, WS_EX_TOOLWINDOW=0x80, WS_EX_NOACTIVATE=0x08000000, WS_EX_TRANSPARENT=0x20;
    private const uint SWP_NOACTIVATE=0x10, SWP_SHOWWINDOW=0x40, SWP_NOMOVE=2, SWP_NOSIZE=1;
    private static readonly IntPtr Topmost=new(-1), NotTopmost=new(-2);
    private const string ClassName="LumaTimer.NativeGlass.R4";
    private readonly IntPtr overlay;
    private IntPtr hwnd;
    private bool? topmost;
    private bool material; private IntPtr customGlass; public bool CustomComposition=>customGlass!=IntPtr.Zero; public int LastCompositionError {get;private set;}
    private static readonly WndProc Callback=WindowProc;
    [UnmanagedFunctionPointer(CallingConvention.Winapi)] private delegate IntPtr WndProc(IntPtr hwnd,uint msg,IntPtr w,IntPtr l);
    [StructLayout(LayoutKind.Sequential,CharSet=CharSet.Unicode)] private struct WndClass {public uint Style;public WndProc Proc;public int ClassExtra,WindowExtra;public IntPtr Instance,Icon,Cursor,Background;public string? MenuName;public string ClassName;}
    [StructLayout(LayoutKind.Sequential)] private struct Rect {public int Left,Top,Right,Bottom;}
    [StructLayout(LayoutKind.Sequential)] private struct PaintStruct {public IntPtr Hdc;public int Erase;public Rect Paint;public int Restore,IncUpdate;[MarshalAs(UnmanagedType.ByValArray,SizeConst=32)] public byte[] Reserved;}
    [StructLayout(LayoutKind.Sequential)] private struct Margins {public int Left,Right,Top,Bottom;}
    [StructLayout(LayoutKind.Sequential)] private struct AccentPolicy {public int State,Flags,Color,Animation;}
    [StructLayout(LayoutKind.Sequential)] private struct CompositionAttribute {public int Attribute;public IntPtr Data;public UIntPtr Size;}
    [DllImport("user32.dll",CharSet=CharSet.Unicode,SetLastError=true)] private static extern ushort RegisterClassW(ref WndClass wc);
    [DllImport("user32.dll",CharSet=CharSet.Unicode,SetLastError=true)] private static extern IntPtr CreateWindowExW(uint exStyle,string cls,string title,uint style,int x,int y,int width,int height,IntPtr parent,IntPtr menu,IntPtr instance,IntPtr param);
    [DllImport("kernel32.dll",CharSet=CharSet.Unicode)] private static extern IntPtr GetModuleHandleW(string? name);
    [DllImport("user32.dll")] private static extern IntPtr DefWindowProcW(IntPtr hwnd,uint msg,IntPtr w,IntPtr l);
    [DllImport("user32.dll")] private static extern bool DestroyWindow(IntPtr hwnd);
    [DllImport("user32.dll")] private static extern bool GetWindowRect(IntPtr hwnd,out Rect rect);
    [DllImport("user32.dll")] private static extern bool SetWindowPos(IntPtr hwnd,IntPtr insertAfter,int x,int y,int cx,int cy,uint flags);
    [DllImport("user32.dll")] private static extern bool ShowWindow(IntPtr hwnd,int cmd);
    [DllImport("user32.dll")] private static extern IntPtr BeginPaint(IntPtr hwnd,out PaintStruct ps);
    [DllImport("user32.dll")] private static extern bool EndPaint(IntPtr hwnd,ref PaintStruct ps);
    [DllImport("user32.dll")] private static extern int FillRect(IntPtr hdc,ref Rect rect,IntPtr brush);
    [DllImport("gdi32.dll")] private static extern IntPtr GetStockObject(int index);
    [DllImport("dwmapi.dll")] private static extern int DwmSetWindowAttribute(IntPtr hwnd,int attribute,ref int value,int size);
    [DllImport("dwmapi.dll")] private static extern int DwmExtendFrameIntoClientArea(IntPtr hwnd,ref Margins margins);
    [DllImport("user32.dll")] private static extern int SetWindowCompositionAttribute(IntPtr hwnd,ref CompositionAttribute attribute);
    [DllImport("user32.dll")] private static extern bool IsWindowVisible(IntPtr hwnd);
    [DllImport("LumaGlass.dll",CallingConvention=CallingConvention.StdCall)] private static extern int LumaCreateGlass(IntPtr hwnd,float blur,out IntPtr glass);
    [DllImport("LumaGlass.dll",CallingConvention=CallingConvention.StdCall)] private static extern int LumaSetBlur(IntPtr handle,float amount);
    [DllImport("LumaGlass.dll",CallingConvention=CallingConvention.StdCall)] private static extern void LumaDestroyGlass(IntPtr handle);
    public bool IsVisible => hwnd!=IntPtr.Zero && IsWindowVisible(hwnd);
    public bool MaterialAccepted => material;
    public NativeGlassHost(Window window)
    {
        overlay=new WindowInteropHelper(window).Handle;
        var instance=GetModuleHandleW(null);
        var wc=new WndClass{Proc=Callback,Instance=instance,ClassName=ClassName,Background=IntPtr.Zero};
        ushort atom=RegisterClassW(ref wc);if(atom==0 && Marshal.GetLastWin32Error()!=1410)throw new Win32Exception();
        hwnd=CreateWindowExW(WS_EX_TOOLWINDOW|WS_EX_NOACTIVATE|WS_EX_TRANSPARENT,ClassName,"",WS_POPUP,0,0,1,1,IntPtr.Zero,IntPtr.Zero,instance,IntPtr.Zero);
        if(hwnd==IntPtr.Zero)throw new Win32Exception();
    }
    private static IntPtr WindowProc(IntPtr hwnd,uint msg,IntPtr w,IntPtr l)
    {
        if(msg==0x14)return new IntPtr(1); // erase: leave translucent DWM frame untouched
        if(msg==0x0F){var dc=BeginPaint(hwnd,out var ps);if(dc!=IntPtr.Zero)FillRect(dc,ref ps.Paint,GetStockObject(4));EndPaint(hwnd,ref ps);return IntPtr.Zero;}
        if(msg==0x84)return new IntPtr(-1); // hit-test transparent; controls are in the upper window
        if(msg==0x21)return new IntPtr(3); // no activation
        return DefWindowProcW(hwnd,msg,w,l);
    }
    public bool Apply(bool dark,bool enabled,bool acrylicFrosting)
    {
        if(hwnd==IntPtr.Zero)return false;
        int mode=dark?1:0;DwmSetWindowAttribute(hwnd,20,ref mode,4);
        int corner=2;DwmSetWindowAttribute(hwnd,33,ref corner,4);
        int border=unchecked((int)0xFFFFFFFE);DwmSetWindowAttribute(hwnd,34,ref border,4);
        int backdrop=1;DwmSetWindowAttribute(hwnd,38,ref backdrop,4);
        var m=new Margins{Left=-1,Right=-1,Top=-1,Bottom=-1};
        DwmExtendFrameIntoClientArea(hwnd,ref m);
        // Explicitly tint the compositor acrylic, not the WPF content.
        if(!enabled && customGlass!=IntPtr.Zero){LumaDestroyGlass(customGlass);customGlass=IntPtr.Zero;}
        material=false;
        if(enabled){try{if(customGlass==IntPtr.Zero){Accent(dark,0);LastCompositionError=LumaCreateGlass(hwnd,acrylicFrosting?32f:12f,out customGlass);} else {LastCompositionError=LumaSetBlur(customGlass,acrylicFrosting?32f:12f);}material=customGlass!=IntPtr.Zero && LastCompositionError>=0;}catch(Exception ex){LastCompositionError=ex.HResult;}}
        if(!material && enabled)material=Accent(dark,acrylicFrosting?4:3);
        if(!material && enabled)material=Accent(dark,acrylicFrosting?3:4);
        if(!material && enabled){backdrop=3;material=DwmSetWindowAttribute(hwnd,38,ref backdrop,4)==0;}
        if(!material){Accent(dark,0);ShowWindow(hwnd,0);}
        return material;
    }
    private bool Accent(bool dark,int state)
    {
        var p=new AccentPolicy{State=state,Flags=0,Color=dark?(state==3?unchecked((int)0x180D0D0D):unchecked((int)0x300D0D0D)):(state==3?unchecked((int)0x14FFFFFF):unchecked((int)0x28FFFFFF))};
        IntPtr data=Marshal.AllocHGlobal(Marshal.SizeOf<AccentPolicy>());
        try{Marshal.StructureToPtr(p,data,false);var a=new CompositionAttribute{Attribute=19,Data=data,Size=(UIntPtr)Marshal.SizeOf<AccentPolicy>()};return SetWindowCompositionAttribute(hwnd,ref a)!=0;}catch{return false;}finally{Marshal.FreeHGlobal(data);}
    }
    public void Sync(Window window)
    {
        if(hwnd==IntPtr.Zero)return;
        if(!material || !window.IsVisible || window.WindowState==WindowState.Minimized){ShowWindow(hwnd,0);return;}
        if(!GetWindowRect(overlay,out var r))return;
        if(topmost!=window.Topmost){topmost=window.Topmost;SetWindowPos(hwnd,window.Topmost?Topmost:NotTopmost,0,0,0,0,SWP_NOMOVE|SWP_NOSIZE|SWP_NOACTIVATE);}
        SetWindowPos(hwnd,overlay,r.Left,r.Top,r.Right-r.Left,r.Bottom-r.Top,SWP_NOACTIVATE|SWP_SHOWWINDOW);
    }
    public bool IsAligned(){return GetWindowRect(overlay,out var a)&&GetWindowRect(hwnd,out var b)&&a.Left==b.Left&&a.Top==b.Top&&a.Right==b.Right&&a.Bottom==b.Bottom;}
    public void Dispose(){if(customGlass!=IntPtr.Zero){LumaDestroyGlass(customGlass);customGlass=IntPtr.Zero;}if(hwnd!=IntPtr.Zero){DestroyWindow(hwnd);hwnd=IntPtr.Zero;}}
}