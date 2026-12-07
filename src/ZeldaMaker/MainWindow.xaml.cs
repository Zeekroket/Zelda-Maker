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
    private Cell? hoverCell;
    private WorkspaceProject? project;
    private GraphicDraftEditor? draft;
    private NativeFootprintEvidence? nativeEvidence;
    private VerifiedRom? sourceRom;
    private CgbFrame? originalFrame;
    private Placement? draggedPlacement;
    private Cell? grabbedCell;
    private Point dragOrigin;
    private bool dragging;
    private int scale = 3;

    public MainWindow() => InitializeComponent();

    private void OpenRom_Click(object sender, RoutedEventArgs e)
    {
        CancelDrag();
        if(!ConfirmDiscard()) return;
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
            var rom=VerifiedRom.Open(dialog.FileName);
            var next = new LadxOverworldRenderer(rom);
            var candidate = next.RenderNativeRoom(0xA2, 0);
            if (candidate.CompleteFrame() is null)
                throw new InvalidDataException("Default room graphics are unresolved.");
            var nextCatalog = new OverworldAssetCatalog(next);
            var nextProject=new WorkspaceProject("Untitled project",rom.Sha256,
                new ProjectState(new ProjectId(Guid.NewGuid())),NativeModelRules.RoomIdentity(0xA2,RoomEvidence.Primary));
            renderer = next;
            sourceRom=rom;
            catalog = nextCatalog;
            project=nextProject;
            draft=new GraphicDraftEditor(nextProject.Session,ResolveDraftAppearance);
            EditDraftInput.IsChecked=false;
            EditDraftInput.IsEnabled=true;
            UpdateProjectStatus();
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
        CancelDrag();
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
        var room=NativeModelRules.RoomIdentity(candidate.Slot,alternate?RoomEvidence.AlternateCandidate:RoomEvidence.Primary);
        var context=new AssetRoomContext(candidate.Slot,alternate);
        var evidence=NativeFootprintEvidence.Read(renderer!,context);
        var composed=draft?.Compose(room,next,candidate.FramePageOffset)??next;
        Present(composed,VisualTreeHelper.GetDpi(RoomImage),scale);
        originalFrame=next;
        frame=composed;
        RoomStatus.Text = $"Room {candidate.Slot:X2} • tileset {candidate.Context.Tileset:X2} • animation {candidate.Context.Animation:X2} / page {candidate.FramePageOffset:X2}" +
            (candidate.UsesSpecialContext ? " • native room-07 context" : "") +
            (alternate ? " • alternate" : " • primary") +
            " • 320/320 resolved subtiles • raw CGB colors";
        ErrorStatus.Text = "";
        CellStatus.Text = "Cell: —";
        currentContext=context;
        nativeEvidence=evidence;
        currentPage = candidate.FramePageOffset;
        project?.Session.Navigate(room);
        hoverCell=null;
        inspectionCell=null;
        UpdateInspection();
        RefreshCatalog();
        UpdateFootprint();
        UpdateProjectStatus();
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
        bool inside=CgbGraphics.TryMapRoomCell(x,y,scale,out int col,out int row);
        hoverCell=inside?new Cell(col,row):null;
        if(draggedPlacement is not null && e.LeftButton==MouseButtonState.Pressed)
            dragging|=Math.Abs(point.X-dragOrigin.X)>=SystemParameters.MinimumHorizontalDragDistance ||
                Math.Abs(point.Y-dragOrigin.Y)>=SystemParameters.MinimumVerticalDragDistance;
        CellStatus.Text=inside?$"Cell: {col}, {row}":"Cell: —";
        UpdateFootprint();
    }

    private void RoomImage_MouseLeave(object sender, MouseEventArgs e)
    {
        hoverCell=null;
        CellStatus.Text="Cell: —";
        UpdateFootprint();
    }

    private void RoomImage_SelectCell(object sender, MouseButtonEventArgs e)
    {
        if (catalog is null || currentContext is null || frame is null) return;
        var point=e.GetPosition(RoomImage);
        var dpi=VisualTreeHelper.GetDpi(RoomImage);
        if (!CgbGraphics.TryMapRoomCell((int)Math.Floor(point.X*dpi.DpiScaleX),
            (int)Math.Floor(point.Y*dpi.DpiScaleY),scale,out int x,out int y)) return;
        RoomImage.Focus();
        CancelDrag();
        inspectionCell=new Cell(x,y);
        UpdateInspection();
        if(EditDraftInput.IsChecked==true) CommitDraftAt(inspectionCell);
        else if(FootprintInput.IsChecked!=true)
        {
            SelectInspection();
            if(project is not null && draft?.Hit(project.Session.CurrentRoom,inspectionCell,currentPage) is Placement hit)
            {
                draggedPlacement=hit;grabbedCell=inspectionCell;dragOrigin=point;
                if(!RoomImage.CaptureMouse()) CancelDrag();
            }
        }
        UpdateFootprint();
        e.Handled=true;
    }

    private void RoomImage_ReleaseCell(object sender,MouseButtonEventArgs e)
    {
        if(draggedPlacement is not Placement placement || grabbedCell is not Cell grabbed) return;
        bool moved=dragging;
        var point=e.GetPosition(RoomImage);
        var dpi=VisualTreeHelper.GetDpi(RoomImage);
        bool inside=CgbGraphics.TryMapRoomCell((int)Math.Floor(point.X*dpi.DpiScaleX),
            (int)Math.Floor(point.Y*dpi.DpiScaleY),scale,out int x,out int y);
        CancelDrag();
        if(moved && inside && project is not null && draft is not null &&
            GraphicDraftEditor.TryDragAnchor(placement.Anchor,grabbed,new Cell(x,y),out var anchor))
        {
            var result=draft.Move(project.Session.CurrentRoom,placement.Id,anchor,currentPage);
            if(result.Result==EditResult.Applied) inspectionCell=new Cell(x,y);
            FinishDraft(result);
        }
        else if(moved) ErrorStatus.Text="Drag cancelled; original draft placement retained.";
        UpdateInspection();
        UpdateFootprint();
        e.Handled=true;
    }

    private void RoomImage_LostCapture(object sender,MouseEventArgs e)
    {
        draggedPlacement=null;grabbedCell=null;dragging=false;
        UpdateFootprint();
    }

    private void CancelDrag()
    {
        draggedPlacement=null;grabbedCell=null;dragging=false;
        if(RoomImage?.IsMouseCaptured==true) RoomImage.ReleaseMouseCapture();
    }

    private void Grid_Changed(object sender,RoutedEventArgs e) => UpdateInspection();

    private void UpdateInspection()
    {
        if(RoomImage is null || GridInput is null) return;
        RoomImage.SetInspection(GridInput.IsChecked==true,inspectionCell?.X,inspectionCell?.Y);
        if(inspectionCell is not Cell cell || catalog is null || currentContext is null)
        {
            if(NativeCellDetails is not null) NativeCellDetails.Text="";
            return;
        }
        var asset=InspectAsset(cell);
        if(NativeCellDetails is not null && nativeEvidence is not null && sourceRom is not null)
        {
            var authored=catalog.OverlayAt(currentContext,cell.X,cell.Y);
            var candidates=nativeEvidence.At(cell.X,cell.Y);
            var refs=string.Join(", ",candidates.Select(c=>$"{c.Binding.Id.Value:X2} (#{c.Binding.Key.Ordinal})"));
            NativeCellDetails.Text=$"Original overlay: {authored.NativeId:X2}\nNative command footprint candidates: {candidates.Count}"+
                (candidates.Count==0?"":$" — {refs}")+
                $"\nRaw original overlay physics flag: {NativeOverworldPhysics.Read(sourceRom,authored.NativeId):X2}"+
                "\nAuthored graphic evidence, not verified runtime ownership.";
        }
        CellStatus.Text=$"Cell: {cell.X}, {cell.Y} • {asset.Name}";
        AutomationProperties.SetHelpText(RoomImage,CellStatus.Text);
    }

    private void RoomImage_KeyDown(object sender,KeyEventArgs e)
    {
        if(catalog is null || currentContext is null || frame is null) return;
        if((Keyboard.Modifiers&ModifierKeys.Control)!=0)
        {
            if(e.Key==Key.Z) { if((Keyboard.Modifiers&ModifierKeys.Shift)!=0) Redo_Click(sender,e); else Undo_Click(sender,e);e.Handled=true; }
            else if(e.Key==Key.Y) { Redo_Click(sender,e);e.Handled=true; }
            else if(e.Key==Key.C) { SelectInspection();e.Handled=true; }
            return;
        }
        if(e.Key==Key.Delete) { Remove_Click(sender,e);e.Handled=true;return; }
        if(e.Key is not (Key.Up or Key.Down or Key.Left or Key.Right or Key.Enter or Key.Escape)) return;
        if(e.Key==Key.Escape)
        {
            CancelDrag();
            inspectionCell=null;hoverCell=null; CellStatus.Text="Cell: —";
            AutomationProperties.SetHelpText(RoomImage,"Use arrow keys to inspect a cell and Enter to select it.");
            UpdateInspection();UpdateFootprint();e.Handled=true;return;
        }
        inspectionCell??=new Cell(0,0);
        if(e.Key==Key.Enter) { if(EditDraftInput.IsChecked==true) CommitDraftAt(inspectionCell);
            else if(FootprintInput.IsChecked!=true) SelectInspection(); }
        else
        {
            var direction=e.Key switch { Key.Up=>CardinalDirection.North,Key.Down=>CardinalDirection.South,
                Key.Left=>CardinalDirection.West,_=>CardinalDirection.East };
            if((Keyboard.Modifiers&ModifierKeys.Shift)!=0 && draft is not null && project is not null)
            {
                var placement=draft.Hit(project.Session.CurrentRoom,inspectionCell,currentPage);
                if(placement is not null && OverworldNavigation.TryMoveCell(placement.Anchor,direction,out var anchor))
                {
                    var result=draft.Move(project.Session.CurrentRoom,placement.Id,anchor,currentPage);
                    if(result.Result==EditResult.Applied &&
                        OverworldNavigation.TryMoveCell(inspectionCell,direction,out var moved)) inspectionCell=moved;
                    FinishDraft(result);
                }
            }
            else if(OverworldNavigation.TryMoveCell(inspectionCell,direction,out var next)) inspectionCell=next;
        }
        UpdateInspection();
        hoverCell=null;
        UpdateFootprint();
        e.Handled=true;
    }

    private void SelectInspection()
    {
        if(catalog is null || currentContext is null || inspectionCell is not Cell cell) return;
        var asset=InspectAsset(cell);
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
        UpdateFootprint();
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
        UpdateFootprint();
    }

    private void GoToAssetRoom_Click(object sender,RoutedEventArgs e)
    {
        if (CatalogList.SelectedItem is not CatalogRow row || row.Reference is not AssetRoomContext reference)
            return;
        NavigateTo(reference.Slot,reference.Alternate,0);
    }

    private void Footprint_Changed(object sender,RoutedEventArgs e) => UpdateFootprint();

    private void UpdateFootprint()
    {
        if(RoomImage is null || FootprintInput is null || FootprintStatus is null || CatalogList is null) return;
        if(dragging && draggedPlacement is Placement moving && grabbedCell is Cell grabbed &&
            project is not null && draft is not null)
        {
            if(hoverCell is Cell target && GraphicDraftEditor.TryDragAnchor(moving.Anchor,grabbed,target,out var destination) &&
                ResolveDraftAppearance(moving.Asset,moving.Room,currentPage) is DraftAppearance appearance)
            {
                var moveError=draft.MoveError(moving.Room,moving.Id,destination,currentPage);
                RoomImage.SetFootprint(appearance.Cells,destination.X,destination.Y,ToThumbnail(appearance.Frame),moveError is null);
                FootprintStatus.Text=moveError??"Move visual draft here; release to commit.";
            }
            else
            {
                RoomImage.SetFootprint(Array.Empty<FootprintCell>(),null,null,null,false);
                FootprintStatus.Text="Outside-room target; release cancels the drag.";
            }
            return;
        }
        bool previewEnabled=FootprintInput.IsChecked==true || EditDraftInput?.IsChecked==true;
        if(!previewEnabled || CatalogList.SelectedItem is not CatalogRow row ||
            (hoverCell??inspectionCell) is not Cell anchor)
        {
            RoomImage.SetFootprint(Array.Empty<FootprintCell>(),null,null,null,false);
            FootprintStatus.Text=previewEnabled?"Choose an asset and a target cell.":"";
            return;
        }
        var cells=AssetFootprint.Cells(row.Asset);
        bool fits=AssetFootprint.Fits(cells,anchor);
        var graphic=row.IsActiveContext?row.Thumbnail:null;
        string? error=EditDraftInput?.IsChecked==true && project is not null && draft is not null
            ?draft.PlaceError(project.Session.CurrentRoom,row.Asset.Id,anchor,currentPage):null;
        RoomImage.SetFootprint(cells,anchor.X,anchor.Y,graphic,fits&&error is null&&graphic is not null);
        FootprintStatus.Text=error??(cells.Count==0?"Graphic footprint unresolved.":!fits?"Footprint extends outside the room.":
            !row.IsActiveContext?"Reference asset: current-room appearance unverified.":
            "Graphic footprint fits; visual draft only. Native placement and collision are not yet qualified.");
    }

    private void UpdateProjectStatus()
    {
        if(project is null) { ProjectStatus.Text="No project session."; return; }
        ProjectStatus.Text=project.Name+(project.HasEdits?" *":"")+" — in-memory visual draft; not saved";
        UndoDraft.IsEnabled=project.Session.CanUndo;
        RedoDraft.IsEnabled=project.Session.CanRedo;
        RemoveDraft.IsEnabled=project.HasEdits;
    }

    private DraftAppearance? ResolveDraftAppearance(AssetId id,RoomId room,int page)
    {
        if(catalog is null || room.Map!="overworld") return null;
        var asset=catalog.Assets.SingleOrDefault(a=>a.Id==id);
        if(asset is null) return null;
        var context=new AssetRoomContext(room.Room,room.Variant=="alternate-candidate");
        var candidate=catalog.Preview(asset,context,page);
        return candidate.Frame is null?null:new DraftAppearance(AssetFootprint.Cells(asset),candidate.Frame);
    }

    private OverworldAssetDefinition InspectAsset(Cell cell)
    {
        var placement=project is null?null:draft?.Hit(project.Session.CurrentRoom,cell,currentPage);
        return placement is not null
            ? catalog!.Assets.Single(a=>a.Id==placement.Asset)
            : catalog!.OverlayAt(currentContext!,cell.X,cell.Y);
    }

    private void CommitDraftAt(Cell anchor)
    {
        if(draft is null || project is null || CatalogList.SelectedItem is not CatalogRow row)
        { ErrorStatus.Text="Select a contextual graphic candidate first.";return; }
        FinishDraft(draft.Place(project.Session.CurrentRoom,row.Asset.Id,anchor,currentPage));
    }

    private void FinishDraft(DraftOperation result)
    {
        ErrorStatus.Text=result.Message;
        if(result.Result==EditResult.Applied) RefreshDraftFrame();
    }

    private void RefreshDraftFrame()
    {
        if(draft is null || project is null || originalFrame is null) return;
        frame=draft.Compose(project.Session.CurrentRoom,originalFrame,currentPage);
        Present(frame,VisualTreeHelper.GetDpi(RoomImage),scale);
        UpdateInspection();
        UpdateProjectStatus();
        UpdateFootprint();
    }

    private void Undo_Click(object sender,RoutedEventArgs e)
    {
        CancelDrag();
        if(project?.Session.Undo()==true) { RefreshDraftFrame();ErrorStatus.Text="Draft change undone."; }
    }

    private void Redo_Click(object sender,RoutedEventArgs e)
    {
        CancelDrag();
        if(project?.Session.Redo()==true) { RefreshDraftFrame();ErrorStatus.Text="Draft change restored."; }
    }

    private void Remove_Click(object sender,RoutedEventArgs e)
    {
        if(project is null || draft is null || inspectionCell is not Cell cell) return;
        var placement=draft.Hit(project.Session.CurrentRoom,cell,currentPage);
        if(placement is null) { ErrorStatus.Text="Only draft placements can be removed.";return; }
        FinishDraft(draft.Remove(project.Session.CurrentRoom,placement.Id));
    }

    private bool ConfirmDiscard() => project?.HasEdits!=true ||
        MessageBox.Show(this,"Discard unsaved project edits? Saving is not available in this development build.",
            "Unsaved edits",MessageBoxButton.YesNo,MessageBoxImage.Warning)==MessageBoxResult.Yes;

    protected override void OnClosing(System.ComponentModel.CancelEventArgs e)
    {
        if(!ConfirmDiscard()) e.Cancel=true;
        base.OnClosing(e);
    }

    private void Close_Click(object sender, RoutedEventArgs e) => Close();
}
