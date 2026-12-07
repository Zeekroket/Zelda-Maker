using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Microsoft.Win32;
using ZeldaMaker.GameBoy;

namespace ZeldaMaker;

public partial class MainWindow : Window
{
    private LadxOverworldRenderer? renderer;
    private CgbFrame? frame;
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
            Display(candidate);
            renderer = next;
            RoomInput.Text = "A2";
            PageInput.SelectedIndex = 0;
            PageInput.IsEnabled = ShowRoomButton.IsEnabled = true;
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
        try
        {
            Display(renderer.RenderNativeRoom(slot, PageInput.SelectedIndex * 0x40));
        }
        catch (Exception ex) when (ex is InvalidDataException or IOException or ArgumentException or InvalidOperationException)
        {
            ErrorStatus.Text = "Cannot resolve the selected room or graphics page. Previous preview retained.";
        }
    }

    private void Display(LadxRoomGraphicsCandidate candidate)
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
            " • 320/320 resolved subtiles • raw CGB colors";
        ErrorStatus.Text = "";
        CellStatus.Text = "Cell: —";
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
    private void Close_Click(object sender, RoutedEventArgs e) => Close();
}
