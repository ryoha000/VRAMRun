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
        void Check(bool condition, string scenario)
        {
            if (!condition) throw new InvalidOperationException(scenario);
            Console.WriteLine($"OK  {scenario}");
        }
        void Click(System.Windows.Controls.Button button) =>
            button.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Button.ClickEvent));

        window.ToggleAndAdvance();
        window.ToggleAndAdvance();
        window.ToggleAndAdvance();
        Check(window.Rows.SelectedIndex == 4 && window.MarkSummary.Text == "3 件選択中  ·  合計 7.0 GiB",
            "Space advances independently of the checked rows");
        Save("preview.png");
        window.ShowConfirmation();
        Check(window.Targets.Items.Cast<Entry>().Select(e => e.Pid).SequenceEqual([16376, 5108, 2920]),
            "only checked processes are included in confirmation");
        Save("confirm.png");
        if (window.Confirmation.Visibility != Visibility.Visible || window.MainPanel.IsEnabled)
            throw new InvalidOperationException("The confirmation must block the list");
        Click(window.Cancel);
        Check(window.MarkSummary.Visibility == Visibility.Visible && window.Rows.SelectedIndex == 4,
            "cancel retains the marks and cursor");
        window.Move(-1);
        window.ToggleAndAdvance();
        Check(window.MarkSummary.Text.StartsWith("2 件") && window.Rows.SelectedIndex == 4, "unmark and advance");
        window.Present([rows[1] with { Created = 1 }, rows[2] with { Bytes = 512UL * 1048576 }, rows[3]]);
        Check(window.MarkSummary.Text == "1 件選択中  ·  合計 512 MiB", "refresh updates totals and drops reused PIDs");
        Click(window.EscapeButton);
        Check(window.MarkSummary.Visibility == Visibility.Collapsed, "clear marks");
        window.ShowConfirmation();
        Check(window.Targets.Items.Count == 1 && ((Entry)window.Targets.Items[0]).Pid == rows[1].Pid,
            "no marks targets the cursor only");
        Click(window.Cancel);
        window.Present([rows[0] with { CanEnd = false }, rows[1]]);
        window.ToggleAndAdvance();
        Check(window.Rows.SelectedIndex == 1 && window.MarkSummary.Visibility == Visibility.Collapsed,
            "protected process is skipped");
        window.ToggleAndAdvance();
        Check(window.Rows.SelectedIndex == 1 && window.MarkSummary.Visibility == Visibility.Visible, "clamp at last row");
        window.Present([]);
        Check(!window.EndButton.IsEnabled && window.MarkSummary.Visibility == Visibility.Collapsed, "empty list");
        foreach (int count in new[] { 2, 30 })
        {
            window.Present(Enumerable.Range(1, count).Select(i => rows[0] with { Pid = i }).ToList());
            for (int i = 0; i < count; i++) window.ToggleAndAdvance();
            window.ShowConfirmation();
            Arrange();
            double height = window.TargetScroll.ActualHeight;
            Check(window.Targets.Items.Count == count && height > 0 &&
                (window.Targets.ActualHeight > height) == (count > 2), $"confirmation layout for {count} entries");
            Click(window.Cancel);
            Click(window.EscapeButton);
        }

        void Arrange()
        {
            var size = new Size(window.Width, window.Height);
            var root = window.PanelRoot;
            // Flush pending WPF binding/layout work between simulated actions.
            window.Dispatcher.Invoke(() => { }, System.Windows.Threading.DispatcherPriority.ApplicationIdle);
            root.Measure(size);
            root.Arrange(new Rect(size));
            root.UpdateLayout();
        }

        void Save(string name)
        {
            Arrange();
            var bitmap = new RenderTargetBitmap((int)window.Width * 2, (int)window.Height * 2, 192, 192, PixelFormats.Pbgra32);
            bitmap.Render(window.PanelRoot);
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
