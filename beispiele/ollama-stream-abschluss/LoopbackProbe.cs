using System.Net;
using System.Net.Sockets;
using System.Text;

static class LoopbackProbe
{
    internal static async Task<int> RunAsync(string call, string done,
        Func<HttpStatusCode, Stream, CancellationToken, Task<Turn>> parse)
    {
        int failed = 0;
        foreach (var mode in new[] { "finish", "caller-cancel", "body-deadline", "headers-timeout-only" })
        {
            try
            {
                bool pass = await RunCaseAsync(mode, call, done, parse);
                Console.WriteLine($"{(pass ? "PASS" : "FAIL")} loopback-{mode}");
                if (!pass) failed++;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"FAIL loopback-{mode}: {ex.GetType().Name}");
                failed++;
            }
        }
        return failed;
    }

    private static async Task<bool> RunCaseAsync(string mode, string call, string done,
        Func<HttpStatusCode, Stream, CancellationToken, Task<Turn>> parse)
    {
        using var guard = new CancellationTokenSource(TimeSpan.FromSeconds(8));
        using var caller = new CancellationTokenSource();
        using var deadline = new CancellationTokenSource();
        using var body = CancellationTokenSource.CreateLinkedTokenSource(
            guard.Token, caller.Token, deadline.Token);
        byte[] first = Encoding.UTF8.GetBytes(call + "\n");
        byte[] last = Encoding.UTF8.GetBytes(done + "\n");
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        int port = ((IPEndPoint)listener.LocalEndpoint).Port;
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        Task peer = ServeAsync(listener, first, last, release.Task, guard.Token);
        try
        {
            using var client = new HttpClient(new SocketsHttpHandler { UseProxy = false })
                { Timeout = TimeSpan.FromMilliseconds(800) };
            using var response = await client.GetAsync($"http://127.0.0.1:{port}/",
                HttpCompletionOption.ResponseHeadersRead, guard.Token);
            using var raw = await response.Content.ReadAsStreamAsync(guard.Token);
            using var observed = new ObservedBody(raw, first.Length);
            Task<Turn> read = parse(response.StatusCode, observed, body.Token);
            // Das nächste ReadAsync beginnt nach dem vollständigen ersten Frame.
            // Der Peer schreibt den Terminalframe erst nach expliziter Freigabe.
            await observed.ReadingAfterFirst.WaitAsync(guard.Token);
            if (read.IsCompleted) return false;

            if (mode == "caller-cancel") caller.Cancel();
            else if (mode == "body-deadline") deadline.CancelAfter(TimeSpan.FromMilliseconds(150));
            else if (mode == "headers-timeout-only")
            {
                // Negativer Vergleich: Header-Limit ist abgelaufen, der Body
                // liest trotz fehlendem Terminalframe weiter. Kein Body-Budget.
                using var observedWindow = new CancellationTokenSource(TimeSpan.FromMilliseconds(1100));
                try
                {
                    await read.WaitAsync(observedWindow.Token);
                    return false;
                }
                catch (OperationCanceledException) when (observedWindow.IsCancellationRequested)
                {
                    if (read.IsCompleted || body.IsCancellationRequested) return false;
                }
                release.TrySetResult();
            }
            else release.TrySetResult();

            Turn turn = await read.WaitAsync(TimeSpan.FromSeconds(3), guard.Token);
            return mode switch
            {
                "caller-cancel" => caller.IsCancellationRequested && !deadline.IsCancellationRequested
                    && turn.End == StreamEnd.Canceled && turn.Proposals.Count == 0,
                "body-deadline" => deadline.IsCancellationRequested && !caller.IsCancellationRequested
                    && turn.End == StreamEnd.Canceled && turn.Proposals.Count == 0,
                _ => turn.End == StreamEnd.Completed && turn.Proposals.Count == 1
            };
        }
        finally
        {
            guard.Cancel();
            try { await peer; }
            catch (OperationCanceledException) when (guard.IsCancellationRequested) { }
        }
    }

    private static async Task ServeAsync(TcpListener listener, byte[] first, byte[] last,
        Task release, CancellationToken token)
    {
        using var peer = await listener.AcceptTcpClientAsync(token);
        using var net = peer.GetStream();
        using var request = new StreamReader(net, Encoding.ASCII, leaveOpen: true);
        while (await request.ReadLineAsync(token) is { Length: > 0 }) { }
        byte[] headers = Encoding.ASCII.GetBytes("HTTP/1.1 200 OK\r\n" +
            $"Content-Length: {first.Length + last.Length}\r\n" +
            "Content-Type: application/x-ndjson\r\nConnection: close\r\n\r\n");
        await net.WriteAsync(headers, token);
        await net.WriteAsync(first, token);
        await release.WaitAsync(token);
        await net.WriteAsync(last, token);
    }

    // Kapselt die echte Netzwerklesung, puffert aber nichts und simuliert keine Cancellation.
    private sealed class ObservedBody(Stream inner, int firstFrameLength) : Stream
    {
        private readonly TaskCompletionSource reading =
            new(TaskCreationOptions.RunContinuationsAsynchronously);
        private int received;
        internal Task ReadingAfterFirst => reading.Task;
        public override async ValueTask<int> ReadAsync(
            Memory<byte> buffer, CancellationToken cancellationToken = default)
        {
            // Der Transportaufruf wurde bereits begonnen, bevor das Signal sichtbar wird.
            var pending = inner.ReadAsync(buffer, cancellationToken);
            if (received >= firstFrameLength && !pending.IsCompleted) reading.TrySetResult();
            int receivedNow = await pending;
            received += receivedNow;
            return receivedNow;
        }
        public override bool CanRead => true;
        public override bool CanSeek => false;
        public override bool CanWrite => false;
        public override long Length => throw new NotSupportedException();
        public override long Position { get => throw new NotSupportedException();
            set => throw new NotSupportedException(); }
        public override void Flush() => throw new NotSupportedException();
        public override int Read(byte[] buffer, int offset, int count) => throw new NotSupportedException();
        public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();
        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
        public override void SetLength(long value) => throw new NotSupportedException();
    }
}
