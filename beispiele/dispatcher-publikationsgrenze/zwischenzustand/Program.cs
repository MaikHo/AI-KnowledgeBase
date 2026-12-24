using System.Collections.ObjectModel;
using System.Collections.Specialized;

foreach (bool guard in new[] {true, false})
{
    int epoch = 0;
    var state = new ObservableCollection<string>();
    var observed = new List<string>();
    state.CollectionChanged += (_, e) => {
        if (e.Action == NotifyCollectionChangedAction.Add)
            foreach (string value in e.NewItems!) observed.Add(value);
    };
    void Publish(int source, string value)
    {
        if (guard && source != epoch) return;
        state.Clear();
        state.Add(value);
    }
    using var cancel = new CancellationTokenSource();
    var gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
    async Task Old(CancellationToken token)
    {
        await gate.Task;
        if (!token.IsCancellationRequested) throw new Exception("No cancellation requested");
        // A non-cooperative operation may still return a value.
        Publish(0, "old");
    }
    Task old = Old(cancel.Token);
    epoch++;
    cancel.Cancel();
    gate.SetResult();
    await old; 
    Publish(1, "new");
    if (!cancel.IsCancellationRequested || old.Status != TaskStatus.RanToCompletion ||
        !state.SequenceEqual(new[]{"new"}) || observed.Contains("old") == guard)
        throw new Exception("Unexpected observation");
    Console.WriteLine($"{guard}: final={string.Join(",",state)} events={string.Join(",",observed)} old={old.Status}");
}
