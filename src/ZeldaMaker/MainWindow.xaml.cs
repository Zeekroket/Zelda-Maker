using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Microsoft.Win32;
using ZeldaMaker.GameBoy;
using ZeldaMaker.Core;
using System.Windows.Automation;

namespace ZeldaMaker;

public partial class MainWindow : Window
{
    private LadxOverworldRenderer? renderer;
    private CgbFrame? frame;
    private OverworldAssetCatalog? catalog;
    private AssetRoomContext? currentContext;
    private int currentPage;
    private bool updatingCatalog;
    private Cell? inspectionCell;
    private int scale = 3;

    public MainWindow() => InitializeComponent();

    private void OpenRom_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog
        {
            Title = "Open original Link's Awakening DX US v1.2 ROM",
            Filter = "Game Boy ROM (*.gb;*.gbc)|*.gb;*.gbc|All files (*.*)|*.*",
            CheckFileExists = true,
            Multiselect = false
        };
        if (dialog.ShowDialog(this) != true) return;
        try
        {
            var next = new LadxOverworldRenderer(VerifiedRom.Open(dialog.FileName));
            var candidate = next.RenderNativeRoom(0xA2, 0);
            if (candidate.CompleteFrame() is null)
                throw new InvalidDataException("Default room graphics are unresolved.");
            var nextCatalog = new OverworldAssetCatalog(next);
            renderer = next;
            catalog = nextCatalog;
            Display(candidate);
            RoomInput.Text = "A2";
            PageInput.SelectedIndex = 0;
            AlternateInput.IsChecked = false;
            AlternateInput.IsEnabled = true;
            PageInput.IsEnabled = ShowRoomButton.IsEnabled = true;
            OverviewButton.IsEnabled=true;
            UpdateNavigation();
        }
        catch (Exception ex) when (ex is InvalidDataException or IOException or UnauthorizedAccessException or ArgumentException or InvalidOperationException)
        {
            ErrorStatus.Text = "Cannot open the supported original ROM or resolve its graphics. Previous preview retained.";
        }
    }

    private void ShowRoom_Click(object sender, RoutedEventArgs e)
    {
        if (renderer is null) return;
        if (RoomInput.Text.Length != 2 || !byte.TryParse(RoomInput.Text,
                NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out byte slot))
        {
            ErrorStatus.Text = "Enter a two-digit hexadecimal room (00–FF).";
            return;
        }
        NavigateTo(slot,AlternateInput.IsChecked==true,PageInput.SelectedIndex*0x40);
    }

    private void NavigateTo(int slot,bool alternate,int page)
    {
        if(renderer is null) return;
        try
        {
            var next=alternate ? renderer.RenderAlternateRoom(slot,page) : renderer.RenderNativeRoom(slot,page);
            if(next.UnresolvedCount!=0)
            {
                ErrorStatus.Text=$"Room {slot:X2}: {next.UnresolvedCount}/320 unresolved subtiles. Previous preview retained.";
                return;
            }
            Display(next,alternate);
            RoomInput.Text=slot.ToString("X2",CultureInfo.InvariantCulture);
            AlternateInput.IsChecked=alternate;
            PageInput.SelectedIndex=page/0x40;
            UpdateNavigation();
        }
        catch (Exception ex) when (ex is InvalidDataException or IOException or ArgumentException or InvalidOperationException)
        {
            ErrorStatus.Text="Cannot resolve the selected room or graphics page. Previous preview retained.";
        }
    }

    private void UpdateNavigation()
    {
        if(currentContext is null) return;
        NorthButton.IsEnabled=OverworldNavigation.TryAdjacent(currentContext.Slot,CardinalDirection.North,out _);
        SouthButton.IsEnabled=OverworldNavigation.TryAdjacent(currentContext.Slot,CardinalDirection.South,out _);
        WestButton.IsEnabled=OverworldNavigation.TryAdjacent(currentContext.Slot,CardinalDirection.West,out _);
        EastButton.IsEnabled=OverworldNavigation.TryAdjacent(currentContext.Slot,CardinalDirection.East,out _);
    }

    private void Adjacent_Click(object sender,RoutedEventArgs e)
    {
        if(currentContext is null || sender is not Button {Tag:string tag} ||
            !Enum.TryParse<CardinalDirection>(tag,out var direction)) return;
        if(OverworldNavigation.TryAdjacent(currentContext.Slot,direction,out int next))
            NavigateTo(next,false,0);
    }

    private void Overview_Click(object sender,RoutedEventArgs e)
    {
        if(currentContext is null) return;
        var overview=new RoomOverviewWindow(currentContext.Slot){Owner=this};
        if(overview.ShowDialog()==true) NavigateTo(overview.SelectedRoom,false,0);
        OverviewButton.Focus();
    }

    private void Display(LadxRoomGraphicsCandidate candidate, bool alternate=false)
    {
        var next = candidate.CompleteFrame();
        if (next is null)
        {
            ErrorStatus.Text = $"Room {candidate.Slot:X2}: {candidate.UnresolvedCount}/320 unresolved subtiles. Previous preview retained.";
            return;
        }
        Present(next, VisualTreeHelper.GetDpi(RoomImage), scale);
        frame = next;
        RoomStatus.Text = $"Room {candidate.Slot:X2} • tileset {candidate.Context.Tileset:X2} • animation {candidate.Context.Animation:X2} / page {candidate.FramePageOffset:X2}" +
            (candidate.UsesSpecialContext ? " • native room-07 context" : "") +
            (alternate ? " • alternate" : " • primary") +
            " • 320/320 resolved subtiles • raw CGB colors";
        ErrorStatus.Text = "";
        CellStatus.Text = "Cell: —";
        currentContext = new AssetRoomContext(candidate.Slot,alternate);
        currentPage = candidate.FramePageOffset;
        inspectionCell=null;
        UpdateInspection();
        RefreshCatalog();
    }

    private void Present(CgbFrame source, DpiScale dpi, int factor)
    {
        // Replicate native pixels explicitly. WPF must not interpolate the
        // resulting bitmap to a fractional device-pixel scale.
        var scaled = source.Scale(factor);
        int stride = checked(scaled.Width * 4);
        var bytes = new byte[checked(stride * scaled.Height)];
        for (int i = 0; i < scaled.Pixels.Count; i++)
        {
            var rgb = CgbGraphics.ExpandColor(scaled.Pixels[i].ColorWord);
            bytes[i * 4] = rgb.B;
            bytes[i * 4 + 1] = rgb.G;
            bytes[i * 4 + 2] = rgb.R;
        }
        var bitmap = BitmapSource.Create(scaled.Width, scaled.Height,
            96 * dpi.DpiScaleX, 96 * dpi.DpiScaleY, PixelFormats.Bgr32, null, bytes, stride);
        bitmap.Freeze();
        RoomImage.Width = scaled.Width / dpi.DpiScaleX;
        RoomImage.Height = scaled.Height / dpi.DpiScaleY;
        RoomImage.Source = bitmap;
        PresentationStatus.Text = $"Zoom {factor}x • {scaled.Width}×{scaled.Height} device pixels • DPI {96 * dpi.DpiScaleX:0.#}×{96 * dpi.DpiScaleY:0.#}";
    }

    private void Zoom_Changed(object sender, SelectionChangedEventArgs e)
    {
        if (ZoomInput is null || ZoomInput.SelectedIndex < 0) return;
        scale = ZoomInput.SelectedIndex + 1;
        if (frame is not null) Present(frame, VisualTreeHelper.GetDpi(RoomImage), scale);
    }

    private void Window_DpiChanged(object sender, DpiChangedEventArgs e)
    {
        if (frame is not null) Present(frame, e.NewDpi, scale);
    }

    private void RoomImage_MouseMove(object sender, MouseEventArgs e)
    {
        if (frame is null) return;
        var point = e.GetPosition(RoomImage);
        var dpi = VisualTreeHelper.GetDpi(RoomImage);
        int x = (int)Math.Floor(point.X * dpi.DpiScaleX);
        int y = (int)Math.Floor(point.Y * dpi.DpiScaleY);
        CellStatus.Text = CgbGraphics.TryMapRoomCell(x, y, scale, out int col, out int row)
            ? $"Cell: {col}, {row}" : "Cell: —";
    }

    private void RoomImage_MouseLeave(object sender, MouseEventArgs e) => CellStatus.Text = "Cell: —";

    private void RoomImage_SelectCell(object sender, MouseButtonEventArgs e)
    {
        if (catalog is null || currentContext is null || frame is null) return;
        var point=e.GetPosition(RoomImage);
        var dpi=VisualTreeHelper.GetDpi(RoomImage);
        if (!CgbGraphics.TryMapRoomCell((int)Math.Floor(point.X*dpi.DpiScaleX),
            (int)Math.Floor(point.Y*dpi.DpiScaleY),scale,out int x,out int y)) return;
        RoomImage.Focus();
        inspectionCell=new Cell(x,y);
        UpdateInspection();
        SelectInspection();
        e.Handled=true;
    }

    private void Grid_Changed(object sender,RoutedEventArgs e) => UpdateInspection();

    private void UpdateInspection()
    {
        if(RoomImage is null || GridInput is null) return;
        RoomImage.SetInspection(GridInput.IsChecked==true,inspectionCell?.X,inspectionCell?.Y);
        if(inspectionCell is not Cell cell || catalog is null || currentContext is null) return;
        var asset=catalog.OverlayAt(currentContext,cell.X,cell.Y);
        CellStatus.Text=$"Cell: {cell.X}, {cell.Y} • {asset.Name}";
        AutomationProperties.SetHelpText(RoomImage,CellStatus.Text);
    }

    private void RoomImage_KeyDown(object sender,KeyEventArgs e)
    {
        if(catalog is null || currentContext is null || frame is null) return;
        if(e.Key is not (Key.Up or Key.Down or Key.Left or Key.Right or Key.Enter or Key.Escape)) return;
        if(e.Key==Key.Escape)
        {
            inspectionCell=null; CellStatus.Text="Cell: —";
            AutomationProperties.SetHelpText(RoomImage,"Use arrow keys to inspect a cell and Enter to select it.");
            UpdateInspection();e.Handled=true;return;
        }
        inspectionCell??=new Cell(0,0);
        if(e.Key==Key.Enter) SelectInspection();
        else
        {
            var direction=e.Key switch { Key.Up=>CardinalDirection.North,Key.Down=>CardinalDirection.South,
                Key.Left=>CardinalDirection.West,_=>CardinalDirection.East };
            if(OverworldNavigation.TryMoveCell(inspectionCell,direction,out var next)) inspectionCell=next;
        }
        UpdateInspection();
        e.Handled=true;
    }

    private void SelectInspection()
    {
        if(catalog is null || currentContext is null || inspectionCell is not Cell cell) return;
        var asset=catalog.OverlayAt(currentContext,cell.X,cell.Y);
        var row=(CatalogList.ItemsSource as IEnumerable<CatalogRow>)?.FirstOrDefault(x=>x.Asset.Id==asset.Id);
        if(row is null)
        {
            updatingCatalog=true;
            try { CatalogSearch.Clear();CatalogCategory.SelectedIndex=0; }
            finally { updatingCatalog=false; }
            RefreshCatalog();
            row=(CatalogList.ItemsSource as IEnumerable<CatalogRow>)?.FirstOrDefault(x=>x.Asset.Id==asset.Id);
        }
        if(row is null) return;
        CatalogList.SelectedItem=row;
        CatalogList.ScrollIntoView(row);
    }

    private sealed record CatalogRow(OverworldAssetDefinition Asset, BitmapSource? Thumbnail,
        string Explanation, AssetRoomContext? Reference, bool IsActiveContext)
    {
        public string Name => Asset.Name;
        public string Kind => Asset.Kind.ToString();
        public string ContextLabel => Reference is null ? "Graphic unresolved" : IsActiveContext ? "Current room" : $"Reference {Reference.Slot:X2}"+(Reference.Alternate ? " alt" : "");
    }

    private void CatalogFilter_Changed(object sender, RoutedEventArgs e) => RefreshCatalog();

    private void RefreshCatalog()
    {
        if (updatingCatalog || catalog is null || currentContext is null || CatalogList is null ||
            CatalogSearch is null || CatalogCategory is null || CatalogLocalOnly is null) return;
        var selected = (CatalogList.SelectedItem as CatalogRow)?.Asset.Id;
        OverworldAssetCategory? category = CatalogCategory.SelectedIndex switch
        {
            1 => OverworldAssetCategory.Terrain,
            2 => OverworldAssetCategory.Objects,
            3 => OverworldAssetCategory.Buildings,
            4 => OverworldAssetCategory.Unclassified,
            _ => null
        };
        var assets = OverworldAssetCatalog.Filter(catalog.Assets,CatalogSearch.Text,
            category,CatalogLocalOnly.IsChecked==true ? currentContext : null);
        var rows = new List<CatalogRow>();
        foreach(var asset in assets)
        {
            var reference=OverworldAssetCatalog.ReferenceContext(asset,currentContext);
            bool active=reference==currentContext;
            try
            {
                if(reference is null)
                {
                    rows.Add(new(asset,null,"No resolved observed graphic binding.",null,false));
                    continue;
                }
                var preview = catalog.Preview(asset,reference,active?currentPage:0);
                rows.Add(new(asset,preview.Frame is null ? null : ToThumbnail(preview.Frame),
                    (active ? "" : "Reference artwork only; not verified in the current room. ")+preview.Explanation,
                    reference,active));
            }
            catch(Exception ex) when (ex is InvalidDataException or ArgumentException or InvalidOperationException)
            {
                rows.Add(new(asset,null,"Graphic unavailable in this context.",reference,active));
            }
        }
        CatalogList.ItemsSource=rows;
        CatalogCount.Text=$"{rows.Count} / {catalog.Assets.Count} records";
        CatalogList.SelectedItem=rows.FirstOrDefault(x=>x.Asset.Id==selected);
        if(CatalogList.SelectedItem is null) ClearAssetDetails();
    }

    private static BitmapSource ToThumbnail(CgbFrame frame)
    {
        var bytes=new byte[checked(frame.Width*frame.Height*4)];
        for(int i=0;i<frame.Pixels.Count;i++)
        {
            var pixel=frame.Pixels[i];
            var rgb=CgbGraphics.ExpandColor(pixel.ColorWord);
            bytes[i*4]=rgb.B;
            bytes[i*4+1]=rgb.G;
            bytes[i*4+2]=rgb.R;
            bytes[i*4+3]=pixel.Transparent ? (byte)0 : (byte)255;
        }
        var image=BitmapSource.Create(frame.Width,frame.Height,96,96,PixelFormats.Bgra32,null,bytes,frame.Width*4);
        image.Freeze();
        return image;
    }

    private void ClearAssetDetails()
    {
        AssetName.Text="Select an asset";
        AssetPreview.Source=null;
        AssetDetails.Text="";
        AssetLimitations.Text="";
        GoToAssetRoom.IsEnabled=false;
    }

    private void CatalogSelection_Changed(object sender, SelectionChangedEventArgs e)
    {
        if(AssetName is null) return;
        if(CatalogList.SelectedItem is not CatalogRow row) { ClearAssetDetails(); return; }
        var asset=row.Asset;
        AssetName.Text=asset.Name;
        GoToAssetRoom.IsEnabled=row.Reference is not null && !row.IsActiveContext;
        AssetPreview.Source=row.Thumbnail;
        AssetDetails.Text=$"{asset.Category} • {asset.Kind}\n{row.Explanation}\nObserved room variants: {asset.ObservedContexts.Count}" +
            (asset.Macro is null ? "" : $"\nFootprint cells: {asset.Macro.Cells.Count}\nContext rule: {asset.Macro.ContextRule}");
        AssetLimitations.Text=asset.PlacementLimitation+$"\n\nNative ID: {asset.NativeId:X2}\n{asset.Id.Value}";
    }

    private void GoToAssetRoom_Click(object sender,RoutedEventArgs e)
    {
        if (CatalogList.SelectedItem is not CatalogRow row || row.Reference is not AssetRoomContext reference)
            return;
        NavigateTo(reference.Slot,reference.Alternate,0);
    }

    private void Close_Click(object sender, RoutedEventArgs e) => Close();
}
