using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace ZeldaMaker;

// Image normally draws to RenderSize, which can include a rounded arrange
// extent. The already replicated bitmap must instead retain its exact
// device-pixel dimensions. Snap its origin only; do not resize it to fit
// the layout slot or introduce a second pair of edge-snap constraints.
public sealed class PhysicalPixelImage : Image
{
    protected override void OnRender(DrawingContext dc)
    {
        if (Source is not BitmapSource bitmap) return;
        var dpi = VisualTreeHelper.GetDpi(this);
        var bounds = new Rect(0, 0,
            bitmap.PixelWidth / dpi.DpiScaleX,
            bitmap.PixelHeight / dpi.DpiScaleY);
        var origin = new GuidelineSet(new[] { 0.0 }, new[] { 0.0 });
        origin.Freeze();
        dc.PushGuidelineSet(origin);
        dc.DrawImage(bitmap, bounds);
        dc.Pop();
    }
}
