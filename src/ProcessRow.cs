using System.ComponentModel;

namespace VRAMRun;

// ListBox selection tracks the cursor. Marks are independent of keyboard focus.
internal sealed class ProcessRow(Entry entry, ulong peak) : INotifyPropertyChanged
{
    public Entry Process { get; } = entry;
    public double BarWidth { get; } = Math.Clamp(96d * entry.Bytes / Math.Max(1UL, peak), 2, 96);

    public bool Marked
    {
        get;
        set
        {
            if (!Process.CanEnd || field == value) return;
            field = value;
            PropertyChanged?.Invoke(this, new(nameof(Marked)));
        }
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public static string Total(IEnumerable<Entry> entries)
    {
        double mib = entries.Sum(e => (double)e.Bytes) / 1048576;
        return mib switch
        {
            >= 1024 => $"{mib / 1024:N1} GiB",
            < 1 => "< 1 MiB",
            _ => $"{mib:N0} MiB"
        };
    }
}
