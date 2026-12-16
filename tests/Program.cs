using VRAMRun;
using System.Diagnostics;

if (args is ["--screenshots", var output])
{
    var preview = new Thread(() => Screenshots.Render(output));
    preview.SetApartmentState(ApartmentState.STA);
    preview.Start();
    preview.Join();
    return;
}

if (args is ["--child"])
{
    Thread.Sleep(15000);
    return;
}

static void Check(bool passed, string what)
{
    if (!passed) throw new Exception(what);
    Console.WriteLine($"OK  {what}");
}

var samples = new[] {
    new Entry(3, 0, "a.exe", 1024, false),
    new Entry(1, 0, "b.exe", 1024, false),
    new Entry(2, 0, "c.exe", 1UL << 34, false)
};
Check(Gpu.Rank(samples).Select(e => e.Pid).SequenceEqual([2, 1, 3]), "64-bit ranking and stable ties");
Check(samples[0].Amount == "< 1", "small allocations");

using var child = Process.Start(new ProcessStartInfo(Environment.ProcessPath!, "--child") { UseShellExecute = false })!;
using var handle = Processes.OpenProcess(Processes.Query, false, child.Id);
var entry = Processes.Describe(handle, child.Id, 1, child.SessionId)!;
Check(entry.CanEnd == (child.SessionId > 0), "only interactive sessions allow termination");
foreach (var invalid in new[] { entry with { Created = 0 }, entry with { CanEnd = false }, entry with { Path = "wrong" } })
{
    try { Processes.End(invalid); throw new Exception("invalid termination accepted"); }
    catch (InvalidOperationException) { Check(!child.HasExited, "refused stale or protected entry"); }
}
if (child.SessionId > 0)
{
    using var second = Process.Start(new ProcessStartInfo(Environment.ProcessPath!, "--child") { UseShellExecute = false })!;
    using var secondHandle = Processes.OpenProcess(Processes.Query, false, second.Id);
    var other = Processes.Describe(secondHandle, second.Id, 1, second.SessionId)!;
    var failures = Processes.EndBatch([entry, other with { Created = 0 }, other]);
    Check(failures.Count == 1 && failures[0].Contains($"PID {second.Id}"),
        "report the stale target without interrupting the batch");
    Check(child.HasExited && second.HasExited, "terminated both test children");
}
else
{
    // A service-hosted runner cannot exercise interactive termination.
    Check(!entry.CanEnd, "session zero is protected");
    if (!child.HasExited) child.Kill();
}

if (args is ["--gpu"])
{
    var gpus = Gpu.Enumerate();
    Check(gpus.Length > 0, "found hardware");
    foreach (var gpu in gpus)
    {
        var sw = Stopwatch.StartNew();
        var rows = gpu.Read();
        Console.WriteLine($"{gpu.Label}  {rows.Count} processes in {sw.ElapsedMilliseconds} ms");
        Check(rows.All(r => r.Bytes > 0 && r.Pid != Environment.ProcessId), "positive allocations, excludes self");
        Check(rows.SequenceEqual(Gpu.Rank(rows)), "descending VRAM");
        foreach (var row in rows.Take(5)) Console.WriteLine($"  {row.Summary} {row.CanEnd}");
    }
}
