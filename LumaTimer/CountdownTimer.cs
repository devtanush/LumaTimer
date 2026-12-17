using System;
using System.Diagnostics;
namespace LumaTimer;
public sealed class CountdownTimer
{
    private readonly Func<TimeSpan> clock;
    private TimeSpan remainingAtStart, startedAt;
    public TimeSpan Duration { get; private set; }
    public bool Running { get; private set; }
    public bool Finished { get; private set; }
    public CountdownTimer(TimeSpan duration, Func<TimeSpan>? clock = null)
    {
        var stopwatch = Stopwatch.StartNew();
        this.clock = clock ?? (() => stopwatch.Elapsed);
        Configure(duration);
    }
    public TimeSpan Remaining => Running ? MaxZero(remainingAtStart - (clock() - startedAt)) : remainingAtStart;
    public void Configure(TimeSpan duration)
    {
        if (duration <= TimeSpan.Zero || duration > TimeSpan.FromSeconds(5999)) throw new ArgumentOutOfRangeException(nameof(duration));
        Duration = duration; Restart();
    }
    public void Start()
    {
        if (Running) return;
        if (Remaining == TimeSpan.Zero) Restart();
        startedAt = clock(); Running = true; Finished = false;
    }
    public void Pause()
    {
        if (!Running) return;
        var remaining = Remaining; if (remaining == TimeSpan.Zero) return;
        remainingAtStart = remaining; Running = false;
    }
    public void Restart() { Running = false; Finished = false; remainingAtStart = Duration; }
    public bool CheckCompletion()
    {
        if (!Running || Remaining > TimeSpan.Zero) return false;
        Running = false; Finished = true; remainingAtStart = TimeSpan.Zero; return true;
    }
    public string Display
    {
        get { int seconds = (int)Math.Ceiling(Remaining.TotalSeconds); return $"{seconds / 60:00}:{seconds % 60:00}"; }
    }
    public double Fraction => Math.Clamp(Remaining.TotalSeconds / Duration.TotalSeconds, 0, 1);
    private static TimeSpan MaxZero(TimeSpan value) => value > TimeSpan.Zero ? value : TimeSpan.Zero;
}