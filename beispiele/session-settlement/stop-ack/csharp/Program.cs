// Synthetic in-process host oracle: not the OpenCode implementation.
foreach (var mode in new[] { "none", "before-stop", "during-cleanup", "repeated-stop" })
    await Probe(mode).WaitAsync(TimeSpan.FromSeconds(5));

static async Task Probe(string mode)
{
    var stop = Gate(); var cleanup = Gate(); var release = Gate();
    var successor = Gate(); var finish = Gate(); var terminal = Gate();
    bool pending = mode == "before-stop";
    int drains = 1, ackCount = 0;

    bool Interrupt()
    {
        pending = false; // local intent: clear wakes recorded so far
        if (stop.Task.IsCompleted) return false;
        ++ackCount;
        stop.SetResult();
        return true;
    }

    async Task Worker()
    {
        await stop.Task;
        cleanup.SetResult();
        await release.Task;
        terminal.SetCanceled(); // independent outcome of the first run
        if (pending)
        {
            pending = false;
            ++drains;
            successor.SetResult();
            await finish.Task;
        }
    }

    Task idle = Worker();
    Check(Interrupt());
    await cleanup.Task;
    Check(!idle.IsCompleted && !terminal.Task.IsCompleted && !pending);
    if (mode is "during-cleanup" or "repeated-stop") pending = true;
    if (mode == "repeated-stop") Check(!Interrupt() && !pending);
    release.SetResult();
    if (mode == "during-cleanup")
    {
        await successor.Task;
        Check(terminal.Task.IsCanceled && !idle.IsCompleted && drains == 2);
        finish.SetResult();
    }
    await idle; // successful wait does not mean first run succeeded
    Check(terminal.Task.IsCanceled && idle.IsCompletedSuccessfully && !pending && ackCount == 1);
    Check(drains == (mode == "during-cleanup" ? 2 : 1));
    Console.WriteLine($"{mode}: ack=1; cleanup-blocks-idle=true; first=cancelled; drains={drains}; idle=success");
}
static TaskCompletionSource Gate() => new(TaskCreationOptions.RunContinuationsAsynchronously);
static void Check(bool test) { if (!test) throw new InvalidOperationException("Unexpected host state"); }
