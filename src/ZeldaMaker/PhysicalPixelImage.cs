using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using ZeldaMaker.GameBoy;

namespace ZeldaMaker;

// Image normally draws to RenderSize, which can include a rounded arrange
// extent. The already replicated bitmap must instead retain its exact
// device-pixel dimensions. Snap its origin only; do not resize it to fit
// the layout slot or introduce a second pair of edge-snap constraints.
public sealed class PhysicalPixelImage : Image
{
    private bool showGrid;
    private IReadOnlyList<FootprintCell> footprint=Array.Empty<FootprintCell>();
    private (int X,int Y)? previewAnchor;
    private BitmapSource? preview;
    private bool fits;

    public void SetFootprint(IReadOnlyList<FootprintCell> cells,int? x,int? y,BitmapSource? graphic,bool inside)
    {
        footprint=cells;
        previewAnchor=x is int col && y is int row ? (col,row) : null;
        preview=graphic;
        fits=inside;
        InvalidateVisual();
    }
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
        if(showGrid || inspectionCell is not null || previewAnchor is not null)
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
            if(previewAnchor is { } anchor && footprint.Count>0)
            {
                dc.PushClip(new RectangleGeometry(bounds));
                if(preview is not null)
                {
                    int minX=footprint.Min(c=>c.X),minY=footprint.Min(c=>c.Y);
                    int maxX=footprint.Max(c=>c.X),maxY=footprint.Max(c=>c.Y);
                    dc.PushOpacity(0.65);
                    dc.DrawImage(preview,new Rect((anchor.X+minX)*cellWidth,(anchor.Y+minY)*cellHeight,
                        (maxX-minX+1)*cellWidth,(maxY-minY+1)*cellHeight));
                    dc.Pop();
                }
                var border=new Pen(fits?Brushes.White:Brushes.OrangeRed,2/dpi.DpiScaleX)
                    {DashStyle=DashStyles.Dash};
                foreach(var part in footprint)
                {
                    var rect=new Rect((anchor.X+part.X)*cellWidth,(anchor.Y+part.Y)*cellHeight,cellWidth,cellHeight);
                    dc.DrawRectangle(null,new Pen(Brushes.Black,3/dpi.DpiScaleX),rect);
                    dc.DrawRectangle(null,border,rect);
                }
                dc.Pop();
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
