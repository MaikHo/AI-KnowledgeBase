// Synthetic completion and validation ordering, not a model benchmark.
static void Check(bool success, string message)
{
    if (!success) throw new InvalidOperationException(message);
}

static TaskCompletionSource<int> NewResult() => new(TaskCreationOptions.RunContinuationsAsynchronously);

var fault = NewResult();
var poor = NewResult();
var accepted = NewResult();
var exit = NewResult();
var lateEffects = 0;
async Task<int> LateWorker()
{
    await exit.Task;
    Interlocked.Increment(ref lateEffects);
    return 40;
}
var late = LateWorker();
var initial = Task.WhenAny(fault.Task, poor.Task, accepted.Task, late);
fault.SetException(new InvalidOperationException("synthetic transport failure"));
var first = await initial;
Check(initial.IsCompletedSuccessfully && first == fault.Task && first.IsFaulted,
    "Completion of WhenAny did not imply successful child");
try { _ = await first; throw new Exception("Expected transport failure"); }
catch (InvalidOperationException error) when (error.Message == "synthetic transport failure") { }

var remaining = Task.WhenAny(poor.Task, accepted.Task, late);
poor.SetResult(20);
var low = await remaining;
Check(low == poor.Task && await low < 80 && !accepted.Task.IsCompleted && !late.IsCompleted,
    "Successful transport alone did not pass the explicit quality threshold");

var quality = Task.WhenAny(accepted.Task, late);
accepted.SetResult(90);
var winner = await quality;
Check(winner == accepted.Task && await winner >= 80 && !late.IsCompleted && lateEffects == 0,
    "Quality threshold reached while another candidate is still pending");
exit.SetResult(1);
await late;
Check(lateEffects == 1, "Late effect must still be observed");
Console.WriteLine("fault -> low quality -> accepted -> late worker effect: OK");

var canceled = NewResult();
var outstanding = NewResult();
var race = Task.WhenAny(canceled.Task, outstanding.Task);
canceled.SetCanceled();
var done = await race;
Check(race.IsCompletedSuccessfully && done.IsCanceled && !outstanding.Task.IsCompleted,
    "A canceled first child does not cancel the other child");
try { _ = await done; throw new Exception("Expected cancellation"); }
catch (OperationCanceledException) { }
outstanding.SetResult(90);
Check(await outstanding.Task == 90, "Other candidate still available");
Console.WriteLine("first child canceled; contender remains available: OK");
