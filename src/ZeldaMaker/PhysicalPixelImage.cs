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
    private bool showGrid;
    private (int X,int Y)? inspectionCell;
    public void SetInspection(bool grid,int? x,int? y)
    {
        showGrid=grid;
        inspectionCell=x is int col && y is int row ? (col,row) : null;
        InvalidateVisual();
    }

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
        if(showGrid || inspectionCell is not null)
        {
            double cellWidth=bounds.Width/10,cellHeight=bounds.Height/8;
            var gridPen=new Pen(new SolidColorBrush(Color.FromArgb(110,0,0,0)),1/dpi.DpiScaleX);
            if(showGrid)
            {
                for(int x=1;x<10;x++)
                    dc.DrawLine(gridPen,new Point(x*cellWidth,0),new Point(x*cellWidth,bounds.Height));
                for(int y=1;y<8;y++)
                    dc.DrawLine(gridPen,new Point(0,y*cellHeight),new Point(bounds.Width,y*cellHeight));
            }
            if(inspectionCell is var cell && cell.HasValue)
            {
                double inset=2/dpi.DpiScaleX;
                var rect=new Rect(cell.Value.X*cellWidth+inset,cell.Value.Y*cellHeight+inset,
                    Math.Max(0,cellWidth-2*inset),Math.Max(0,cellHeight-2*inset));
                dc.DrawRectangle(null,new Pen(Brushes.Black,3/dpi.DpiScaleX),rect);
                dc.DrawRectangle(null,new Pen(Brushes.White,1/dpi.DpiScaleX),rect);
            }
        }
        dc.Pop();
    }
}
