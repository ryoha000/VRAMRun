using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;

namespace VRAMRun;

public partial class MainWindow : Window
{
    private Gpu[] devices = [];
    private Gpu? gpu;
    private Entry? pending;
    private bool busy;
    private readonly Dictionary<string, ImageSource?> icons = new(StringComparer.OrdinalIgnoreCase);

    private int maxRows = 6;
    private readonly nint previousWindow;

    public MainWindow() : this(false) { }

    internal MainWindow(bool preview)
    {
        InitializeComponent();
        if (preview) return;
        previousWindow = GetForegroundWindow();
        SourceInitialized += (_, _) => Place();
        Loaded += OnLoaded;
    }

    [DllImport("user32.dll")] private static extern nint GetForegroundWindow();

    private async void OnLoaded(object sender, RoutedEventArgs e)
    {
        Activate();
        await LoadRows();
    }

    private void CloseWindow(object sender, RoutedEventArgs e) => Close();

    private void DragHeader(object sender, MouseButtonEventArgs e)
    {
        if (e.LeftButton == MouseButtonState.Pressed) DragMove();
    }

    private void OnDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (e.ChangedButton == MouseButton.Left &&
            ItemsControl.ContainerFromElement(Rows, e.OriginalSource as DependencyObject) is ListBoxItem)
            AskEnd(sender, e);
    }

    private async void Reload(object sender, RoutedEventArgs e) => await LoadRows();

    private async Task LoadRows()
    {
        if (busy) return;
        busy = true;
        var selected = Rows.SelectedItem as Entry;
        MainPanel.IsEnabled = false;
        try
        {
            devices = await Task.Run(Gpu.Enumerate);
            gpu = devices.FirstOrDefault(g => g.Luid == gpu?.Luid) ?? devices.FirstOrDefault();
            GpuName.Text = gpu?.Name ?? "GPU が見つかりません";
            SwitchGpu.Visibility = Chevron.Visibility = devices.Length > 1 ? Visibility.Visible : Visibility.Collapsed;
            if (gpu is null) throw new InvalidOperationException("専用メモリのある GPU を検出できませんでした。");
            Adapter.ToolTip = devices.Length > 1 ? $"{gpu.Label}    GPU を選択 (Ctrl+G)" : gpu.Label;
            var entries = await Task.Run(() =>
            {
                var rows = gpu.Read();
                return rows.Select(row =>
                {
                    if (!icons.TryGetValue(row.Path, out var image))
                        icons[row.Path] = image = Processes.LoadIcon(row.Path);
                    return row with { Icon = image };
                }).ToList();
            });
            Present(entries, selected);
        }
        catch (Exception ex)
        {
            Rows.ItemsSource = null;
            Count.Text = "";
            Empty.Text = $"{ex.Message}\nF5 で再試行してください。";
            Empty.Visibility = Visibility.Visible;
        }
        finally
        {
            busy = false;
            MainPanel.IsEnabled = true;
            FocusSelection();
        }
    }

    internal void Present(List<Entry> entries, Entry? selected = null)
    {
        Height = 129 + 66 * Math.Clamp(entries.Count, 2, maxRows);
        var rows = entries.Select(row => row with
        {
            BarWidth = Math.Max(2, 96d * row.Bytes / entries[0].Bytes)
        }).ToList();
        Rows.ItemsSource = rows;
        Count.Text = $"{rows.Count} 件";
        Empty.Text = "VRAM を使用しているプロセスは見つかりません。";
        Empty.Visibility = rows.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        Rows.SelectedItem = rows.Find(r => r.Pid == selected?.Pid && r.Created == selected.Created)
                            ?? rows.FirstOrDefault();
    }

    internal void Move(int delta)
    {
        if (Rows.Items.Count == 0) return;
        Rows.SelectedIndex = Math.Clamp(Rows.SelectedIndex + delta, 0, Rows.Items.Count - 1);
        FocusSelection();
    }

    private void FocusSelection()
    {
        if (Rows.SelectedItem is null) { Refresh.Focus(); return; }
        Rows.ScrollIntoView(Rows.SelectedItem);
        Rows.UpdateLayout();
        if (Rows.ItemContainerGenerator.ContainerFromItem(Rows.SelectedItem) is ListBoxItem item)
            item.Focus();
        else Rows.Focus();
    }

    private void ChooseGpu(object sender, RoutedEventArgs e)
    {
        if (devices.Length < 2) { FocusSelection(); return; }
        var menu = new ContextMenu
        {
            PlacementTarget = Adapter, Placement = PlacementMode.Bottom,
            Template = (ControlTemplate)FindResource("DeviceMenu")
        };
        foreach (var device in devices)
        {
            var item = new MenuItem
            {
                Header = device.Label, IsChecked = device == gpu, Style = (Style)FindResource("DeviceItem")
            };
            item.Click += async (_, _) =>
            {
                gpu = device;
                Rows.SelectedItem = null;
                await LoadRows();
            };
            menu.Items.Add(item);
        }
        menu.Closed += (_, _) => { if (!busy) FocusSelection(); };
        menu.IsOpen = true;
        ((MenuItem)menu.Items[Array.IndexOf(devices, gpu)]).Focus();
    }

    private void SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        var row = Rows.SelectedItem as Entry;
        EndButton.IsEnabled = row?.CanEnd == true;
        ActionLabel.Text = row?.CanEnd == false ? "保護中" : "終了";
    }

    private void AskEnd(object sender, RoutedEventArgs e)
    {
        if (busy || Rows.SelectedItem is not Entry { CanEnd: true } row) return;
        ShowConfirmation(row);
    }

    internal void ShowConfirmation(Entry row)
    {
        pending = row;
        Target.Text = row.Summary;
        MainPanel.IsEnabled = false;
        Confirmation.Visibility = Visibility.Visible;
        Cancel.Focus();
    }

    private void Dismiss(object sender, RoutedEventArgs e)
    {
        pending = null;
        Confirmation.Visibility = Visibility.Collapsed;
        MainPanel.IsEnabled = true;
        FocusSelection();
    }

    private async void EndConfirmed(object sender, RoutedEventArgs e)
    {
        if (busy || pending is not { } entry) return;
        pending = null;
        busy = true;
        Confirmation.Visibility = Visibility.Collapsed;
        Empty.Text = "終了中…";
        Rows.ItemsSource = null;
        Empty.Visibility = Visibility.Visible;
        try { await Task.Run(() => Processes.End(entry)); }
        catch (Exception ex)
        {
            if (IsVisible) MessageBox.Show(this, ex.Message, "終了できませんでした", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
        busy = false;
        if (IsVisible) await LoadRows();
    }

    private void OnKey(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape)
        {
            e.Handled = true;
            if (e.IsRepeat) return;
            if (pending is not null) Dismiss(sender, e);
            else Close();
            return;
        }
        if (busy || e.IsRepeat && e.Key is Key.Enter or Key.Delete or Key.Space or Key.F5)
        {
            e.Handled = true;
            return;
        }
        if (pending is not null)
        {
            if (e.Key == Key.Right) { Confirm.Focus(); e.Handled = true; }
            if (e.Key == Key.Left) { Cancel.Focus(); e.Handled = true; }
            return;
        }
        if (Keyboard.Modifiers == ModifierKeys.None && e.Key is Key.Up or Key.W) Move(-1);
        else if (Keyboard.Modifiers == ModifierKeys.None && e.Key is Key.Down or Key.S) Move(1);
        else if (e.Key == Key.F5) Reload(sender, e);
        else if (e.Key == Key.G && Keyboard.Modifiers == ModifierKeys.Control) ChooseGpu(sender, e);
        else if (Rows.IsKeyboardFocusWithin && e.Key is Key.Enter or Key.Delete) AskEnd(sender, e);
        else return;
        e.Handled = true;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct RectPx { public int Left, Top, Right, Bottom; }
    [StructLayout(LayoutKind.Sequential)]
    private struct MonitorInfo { public int Size; public RectPx Screen, Work; public int Flags; }
    [DllImport("user32.dll")] private static extern nint MonitorFromWindow(nint window, uint flags);
    [DllImport("user32.dll")] private static extern bool GetMonitorInfo(nint monitor, ref MonitorInfo info);
    [DllImport("user32.dll")] private static extern bool SetWindowPos(nint hwnd, nint after,
        int x, int y, int width, int height, uint flags);
    [DllImport("dwmapi.dll")] private static extern int DwmSetWindowAttribute(nint hwnd, int attr, ref int val, int size);

    private void Place()
    {
        var hwnd = new WindowInteropHelper(this).Handle;
        int round = 2, dark = 1;
        DwmSetWindowAttribute(hwnd, 33, ref round, 4);
        DwmSetWindowAttribute(hwnd, 20, ref dark, 4);
        var info = new MonitorInfo { Size = Marshal.SizeOf<MonitorInfo>() };
        if (!GetMonitorInfo(MonitorFromWindow(previousWindow, 1), ref info)) return;
        var work = info.Work;
        // Move to the destination display before reading its WPF scale factor.
        const uint moveOnly = 0x15;
        SetWindowPos(hwnd, 0, work.Left, work.Top, 0, 0, moveOnly);
        double scale = VisualTreeHelper.GetDpi(this).DpiScaleX;
        int width = work.Right - work.Left, height = work.Bottom - work.Top;
        Width = Math.Min(Width, width / scale - 16);
        maxRows = Math.Clamp((int)((height / scale - 153) / 66), 2, 6);
        Height = 129 + 66 * maxRows;
        SetWindowPos(hwnd, 0, work.Left + (width - (int)(Width * scale)) / 2,
            work.Top + (height - (int)(Height * scale)) / 3, 0, 0, moveOnly);
    }
}
