using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using Microsoft.Win32;
namespace LumaTimer;
internal static class WindowMaterial
{
    public static bool IsDark => ReadPersonalize("AppsUseLightTheme",1)==0;
    public static bool TransparencyEnabled => ReadPersonalize("EnableTransparency",1)!=0 && !SystemParameters.HighContrast;
    private static int ReadPersonalize(string name,int fallback)
    { try{return (int?)Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize",name,fallback)??fallback;}catch{return fallback;} }
    public static void ApplyPalette(Window window, bool dark, bool glass)
    {
        void Brush(string key, string value) { var b = new SolidColorBrush((Color)ColorConverter.ConvertFromString(value)); b.Freeze(); window.Resources[key]=b; }
        void Gradient(string key, string top, string bottom)
        {
            var b = new LinearGradientBrush((Color)ColorConverter.ConvertFromString(top),(Color)ColorConverter.ConvertFromString(bottom), new Point(0,0),new Point(0.85,1)); b.Freeze();window.Resources[key]=b;
        }
        // FreeBoard's neutral tint, adapted to a native DWM Acrylic surface.
        Gradient("Glass",dark?(glass?"#070D0D0D":"#FF282828"):(glass?"#08FFFFFF":"#FFFDFDFD"),dark?(glass?"#120D0D0D":"#FF222222"):(glass?"#06EDEDED":"#FFF0F0F0"));
        Gradient("GlassEdge",dark?"#34FFFFFF":"#45FFFFFF",dark?"#15FFFFFF":"#18333333");
        Brush("Ink",dark?"#FFF4F4F4":"#FF252525");
        Brush("Muted",dark?"#FFAEAEAE":"#FF545454");
        Gradient("Control",dark?"#19FFFFFF":"#1C333333",dark?"#12FFFFFF":"#12555555");
        Gradient("ControlEdge",dark?"#32FFFFFF":"#CCFFFFFF",dark?"#14FFFFFF":"#22666666");
        Brush("Hover",dark?"#1CFFFFFF":"#10505050");
        Brush("Accent",dark?"#FFE4E4E4":"#FF333333");
        Brush("Track",dark?"#20FFFFFF":"#23666666"); Brush("ProgressInk",dark?"#A8E4E4E4":"#AA333333");
        Gradient("Primary",dark?"#36FFFFFF":"#30333333",dark?"#29FFFFFF":"#24454545");
        Gradient("PrimaryEdge",dark?"#62FFFFFF":"#D9FFFFFF",dark?"#26FFFFFF":"#43666666");
        Brush("MenuSurface",dark?"#FF2D2D2D":"#FFF4F4F4");
        Brush("OnPrimary",dark?"#FFE4E4E4":"#FF252525");
        if (SystemParameters.HighContrast) {
            window.Resources["Glass"]=SystemColors.WindowBrush; window.Resources["Ink"]=SystemColors.WindowTextBrush;
            window.Resources["Muted"]=SystemColors.WindowTextBrush; window.Resources["Control"]=SystemColors.ControlBrush;
            window.Resources["Primary"]=SystemColors.HighlightBrush; window.Resources["OnPrimary"]=SystemColors.HighlightTextBrush;
        }
    }
}