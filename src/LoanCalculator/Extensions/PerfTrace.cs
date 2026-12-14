using System.Diagnostics;

namespace LoanCalculatorMaui.Extensions;

/// <summary>
/// Debug-only stopwatch logging for the three reported slowdowns (first tab visit, slider, modal
/// close). Prints <c>[PERF] name: N ms</c>; compiled to nothing in Release. Run Debug with
/// <c>./run-ios.sh</c> (its log filter includes [PERF]) — Debug numbers overstate Release, so use
/// them to compare before/after, not as absolute figures.
/// </summary>
internal readonly struct PerfTrace : IDisposable
{
#if DEBUG
    private readonly string _name;
    private readonly long _start;

    private PerfTrace(string name)
    {
        _name = name;
        _start = Stopwatch.GetTimestamp();
    }

    public static PerfTrace Measure(string name) => new(name);

    public void Dispose() =>
        Console.WriteLine($"[PERF] {_name}: {Stopwatch.GetElapsedTime(_start).TotalMilliseconds:F0} ms");
#else
    public static PerfTrace Measure(string name) => default;

    public void Dispose() { }
#endif
}
