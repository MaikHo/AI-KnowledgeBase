using System.Threading;

var clock = new ManualClock();
var start = clock.GetTimestamp();
var budget = TimeSpan.FromSeconds(1);
using var user = new CancellationTokenSource();
using var timer = new CancellationTokenSource();
int count = 0;

// The flag permits the negative control: only the timer's signal is tested.
// Neither a real timer nor HTTP is involved in this deterministic probe.
string Classify(string reason, bool checkElapsed)
{
    user.Token.ThrowIfCancellationRequested();
    if (timer.IsCancellationRequested || (checkElapsed && clock.GetElapsedTime(start) >= budget))
        return "Deadline";
    return reason == "length" ? "OutputLimit" : reason == "stop" ? "Complete" : "Unknown";
}

void Expect(string actual, string expected)
{
    if (actual != expected) throw new Exception($"Expected {expected}, got {actual}");
    Console.WriteLine($"{++count}: {actual}");
}

Expect(Classify("length", true), "OutputLimit");
Expect(Classify("stop", true), "Complete");
Expect(Classify("unrecognized", true), "Unknown");
clock.Now = TimeSpan.TicksPerSecond;
Expect(Classify("length", false), "OutputLimit");
Expect(Classify("stop", false), "Complete");
Expect(Classify("length", true), "Deadline");
Expect(Classify("stop", true), "Deadline");
user.Cancel();
try
{
    Classify("stop", true);
    throw new Exception("Cancellation not observed");
}
catch (OperationCanceledException) { Expect("Cancelled", "Cancelled"); }
if (timer.IsCancellationRequested) throw new Exception("Unexpected timer signal");
Console.WriteLine($"Passed {count} assertions. Timer remained unsignaled: {!timer.IsCancellationRequested}");

sealed class ManualClock : TimeProvider
{
    public long Now;
    public override long TimestampFrequency => TimeSpan.TicksPerSecond;
    public override long GetTimestamp() => Now;
}
