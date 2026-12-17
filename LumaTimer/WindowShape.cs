using System.Windows;
using System.Windows.Media;
namespace LumaTimer;
internal static class WindowShape
{
    public static bool Apply(Window window,FrameworkElement surface)
    {
        double w=window.ActualWidth,h=window.ActualHeight;if(w<=0||h<=0)return false;
        // The WPF overlay is per-pixel alpha, with no jagged Win32 region.
        var geometry=new RectangleGeometry(new Rect(0,0,w,h),12,12);geometry.Freeze();surface.Clip=geometry;
        return true;
    }
}
