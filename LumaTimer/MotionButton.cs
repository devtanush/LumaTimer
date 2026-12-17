using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
namespace LumaTimer;
public sealed class MotionButton : Button
{
    private FrameworkElement? hover, focus;
    private ScaleTransform? scale;
    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        hover=GetTemplateChild("Hover") as FrameworkElement;
        focus=GetTemplateChild("Focus") as FrameworkElement;
        if(GetTemplateChild("MotionRoot") is FrameworkElement root) {scale=new ScaleTransform(1,1);root.RenderTransform=scale;}
        UpdateMotion(false);
    }
    protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs e)
    {
        base.OnPropertyChanged(e);
        if(e.Property==IsMouseOverProperty || e.Property==IsPressedProperty || e.Property==IsKeyboardFocusedProperty || e.Property==IsEnabledProperty) UpdateMotion(true);
    }
    private void UpdateMotion(bool animate)
    {
        animate &= SystemParameters.ClientAreaAnimation;
        if(hover!=null) Animate(hover,OpacityProperty,IsPressed?.85:IsMouseOver?1:0,animate?140:0);
        if(focus!=null) Animate(focus,OpacityProperty,IsKeyboardFocused?1:0,animate?140:0);
        if(scale!=null) {
            double target=IsPressed?.965:1;
            Animate(scale,ScaleTransform.ScaleXProperty,target,animate?(IsPressed?90:200):0);
            Animate(scale,ScaleTransform.ScaleYProperty,target,animate?(IsPressed?90:200):0);
        }
    }
    internal static void Animate(Animatable obj,DependencyProperty property,double target,int ms)
    {
        double from=(double)obj.GetValue(property); obj.BeginAnimation(property,null); obj.SetValue(property,target);
        if(ms>0 && Math.Abs(target-from)>.0001) obj.BeginAnimation(property,new DoubleAnimation(from,target,TimeSpan.FromMilliseconds(ms)){EasingFunction=new CubicEase{EasingMode=EasingMode.EaseOut},FillBehavior=FillBehavior.Stop},HandoffBehavior.SnapshotAndReplace);
    }
    internal static void Animate(FrameworkElement obj,DependencyProperty property,double target,int ms)
    {
        double from=(double)obj.GetValue(property);obj.BeginAnimation(property,null);obj.SetValue(property,target);
        if(ms>0 && Math.Abs(target-from)>.0001)obj.BeginAnimation(property,new DoubleAnimation(from,target,TimeSpan.FromMilliseconds(ms)){EasingFunction=new CubicEase{EasingMode=EasingMode.EaseOut},FillBehavior=FillBehavior.Stop},HandoffBehavior.SnapshotAndReplace);
    }
}