using var client = new HttpClient(new SocketsHttpHandler { UseProxy = false }) { Timeout = TimeSpan.FromMilliseconds(300) };
var mode = args[1];
using var budget = new CancellationTokenSource();
if (mode == "budget") budget.CancelAfter(550);
try {
  using var response = await client.GetAsync(args[0],HttpCompletionOption.ResponseHeadersRead,budget.Token);
  response.EnsureSuccessStatusCode();
  using var body = await response.Content.ReadAsStreamAsync(budget.Token);
  using var reader = new StreamReader(body);
  var text = false;
  while (await reader.ReadLineAsync(budget.Token) is { } line) {
    if (line == "text") text = true;
    if (line == "done" && text) { Console.WriteLine("complete"); return 0; }
  }
  Console.WriteLine("no-terminal"); return 2;
} catch (OperationCanceledException) when (budget.IsCancellationRequested) {
  Console.WriteLine("request-deadline"); return 0;
} catch (OperationCanceledException) {
  Console.WriteLine("header-timeout"); return 0;
}
