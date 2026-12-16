using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using VRAMRun;

internal static class Screenshots
{
    // Render the real picker with deterministic example data. No live PID, path
    // or process icon from the running machine is used in the public images.
    public static void Render(string output)
    {
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("ja-JP");
        Directory.CreateDirectory(output);
        var window = new MainWindow(preview: true);
        VisualTreeHelper.SetRootDpi(window, new DpiScale(2, 2));
        window.GpuName.Text = "NVIDIA GeForce RTX 4080";
        window.Chevron.Visibility = window.SwitchGpu.Visibility = Visibility.Visible;
        var rows = new List<Entry>
        {
            Sample("StudioRender.exe", 8420, 5840, "\uE809", "#FFAB76"),
            Sample("python.exe", 16376, 3584, "\uE756", "#97C9FF"),
            Sample("VideoEditor.exe", 5108, 2240, "\uE714", "#D5ACFF"),
            Sample("Browser.exe", 2920, 1296, "\uE774", "#80E5D2"),
            Sample("Photos.exe", 11532, 640, "\uEB9F", "#FFCA84"),
            Sample("HardwareMonitor.exe", 7604, 128, "\uE950", "#C9D0E5")
        };
        window.Present(rows, rows[1]);
        if (window.Rows.SelectedIndex != 1 || window.Height != 525 || !window.EndButton.IsEnabled)
            throw new InvalidOperationException("Unexpected picker state");
        Save("preview.png");
        window.ShowConfirmation(rows[1]);
        Save("confirm.png");
        if (window.Confirmation.Visibility != Visibility.Visible || window.MainPanel.IsEnabled)
            throw new InvalidOperationException("The confirmation must block the list");

        void Save(string name)
        {
            var size = new Size(window.Width, window.Height);
            var root = window.PanelRoot;
            root.Measure(size);
            root.Arrange(new Rect(size));
            root.UpdateLayout();
            var bitmap = new RenderTargetBitmap((int)size.Width * 2, (int)size.Height * 2, 192, 192, PixelFormats.Pbgra32);
            bitmap.Render(root);
            var encoder = new PngBitmapEncoder();
            encoder.Frames.Add(BitmapFrame.Create(bitmap));
            using var stream = File.Create(Path.Combine(output, name));
            encoder.Save(stream);
        }
    }

    private static Entry Sample(string name, int pid, ulong mib, string symbol, string color)
    {
        var visual = new DrawingVisual();
        using (var context = visual.RenderOpen())
        {
            var text = new FormattedText(symbol, CultureInfo.InvariantCulture, FlowDirection.LeftToRight,
                new Typeface("Segoe MDL2 Assets"), 24, (Brush)new BrushConverter().ConvertFromString(color)!, 2);
            context.DrawText(text, new Point((28 - text.Width) / 2, (28 - text.Height) / 2));
        }
        var icon = new RenderTargetBitmap(56, 56, 192, 192, PixelFormats.Pbgra32);
        icon.Render(visual);
        return new(pid, 0, name, mib * 1048576, true) { Icon = icon };
    }
}
