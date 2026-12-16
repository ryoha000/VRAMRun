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

    public MainWindow()
    {
        InitializeComponent();
        MaxHeight = SystemParameters.WorkArea.Height;
    }

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr window, int attribute, ref int value, int size);

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        int dark = 1;
        DwmSetWindowAttribute(new WindowInteropHelper(this).Handle, 20, ref dark, sizeof(int));
    }

    private async void OnLoaded(object sender, RoutedEventArgs e) => await LoadRows();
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
            Chevron.Visibility = devices.Length > 1 ? Visibility.Visible : Visibility.Collapsed;
            if (gpu is null) throw new InvalidOperationException("専用メモリのある GPU を検出できませんでした。");
            Adapter.ToolTip = devices.Length > 1 ? $"{gpu.Label}    GPU を選択 (Ctrl+G)" : gpu.Label;
            var entries = await Task.Run(() =>
            {
                var rows = gpu.Read();
                return rows.Select(row =>
                {
                    if (!icons.TryGetValue(row.Path, out var image))
                        icons[row.Path] = image = Processes.LoadIcon(row.Path);
                    return row with { Icon = image, BarWidth = Math.Max(2, 96d * row.Bytes / rows[0].Bytes) };
                }).ToList();
            });
            Rows.ItemsSource = entries;
            Count.Text = $"{entries.Count} 件";
            Empty.Text = "VRAM を使用しているプロセスは見つかりません。";
            Empty.Visibility = entries.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
            Rows.SelectedItem = entries.Find(r => r.Pid == selected?.Pid && r.Created == selected.Created)
                                ?? entries.FirstOrDefault();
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
        var menu = new ContextMenu { PlacementTarget = Adapter, Placement = PlacementMode.Bottom };
        foreach (var device in devices)
        {
            var item = new MenuItem { Header = device.Label, IsChecked = device == gpu };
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
        ActionLabel.Text = row?.CanEnd == false ? "保護されたプロセス" : "プロセスを終了";
    }

    private void AskEnd(object sender, RoutedEventArgs e)
    {
        if (busy || Rows.SelectedItem is not Entry { CanEnd: true } row) return;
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
        if (e.Key == Key.F5) Reload(sender, e);
        else if (e.Key == Key.G && Keyboard.Modifiers == ModifierKeys.Control) ChooseGpu(sender, e);
        else if (Rows.IsKeyboardFocusWithin && e.Key is Key.Enter or Key.Delete) AskEnd(sender, e);
        else return;
        e.Handled = true;
    }
}
