using Avalonia.Threading;

var dispatcher = Dispatcher.UIThread;
var published = new List<string>();
int epoch = 0;

static void Check(bool predicate, string name)
{
    if (!predicate) throw new InvalidOperationException(name);
    Console.WriteLine(name);
}

using (var cancel = new CancellationTokenSource())
{
    var op = dispatcher.InvokeAsync(() => { published.Add("queued"); }, DispatcherPriority.Background, cancel.Token);
    cancel.Cancel();
    dispatcher.RunJobs();
    Check(op.GetTask().IsCanceled && published.Count == 0, "queued-cancel");
}

using (var cancel = new CancellationTokenSource())
{
    var op = dispatcher.InvokeAsync(() =>
    {
        cancel.Cancel();
        published.Add("still-ran");
    }, DispatcherPriority.Background, cancel.Token);
    dispatcher.RunJobs();
    Check(op.GetTask().IsCompletedSuccessfully && published.SequenceEqual(new[] { "still-ran" }), "started-not-preempted");
}

int first = epoch;
dispatcher.Post(() => { if (first == epoch) published.Add("stale"); });
int second = ++epoch;
dispatcher.Post(() => { if (second == epoch) published.Add("fresh"); });
dispatcher.RunJobs();
Check(published.SequenceEqual(new[] { "still-ran", "fresh" }), "publish-generation-gate");
