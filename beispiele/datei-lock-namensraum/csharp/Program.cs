// Linux-only, synthetic isolated files. No user source or model data.
using System.Diagnostics;
using System.Text;
using System.Text.Json;

if (!OperatingSystem.IsLinux())
    throw new PlatformNotSupportedException("This diagnostic is Linux-specific.");

// A separate .NET process tries a cooperating FileStream open.
if (args is ["dotnet-open", var path])
{
    try
    {
        using var other = File.Open(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
        Console.WriteLine("opened");
    }
    catch (IOException)
    {
        Console.WriteLine("IOException");
    }
    return;
}

static string Child(string executable, params string[] arguments)
{
    var info = new ProcessStartInfo(executable) { UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardError = true };
    foreach (var argument in arguments) info.ArgumentList.Add(argument);
    using var process = Process.Start(info) ?? throw new InvalidOperationException("Could not start child.");
    // Drain both streams concurrently; only controlled tiny fixture outputs are expected.
    var stdout = process.StandardOutput.ReadToEndAsync();
    var stderr = process.StandardError.ReadToEndAsync();
    if (!process.WaitForExit(5000))
    {
        process.Kill(entireProcessTree: true);
        process.WaitForExit();
        throw new TimeoutException("Child did not exit.");
    }
    if (process.ExitCode != 0) throw new InvalidOperationException(stderr.GetAwaiter().GetResult());
    return stdout.GetAwaiter().GetResult().Trim();
}

var operations = new[] { "dotnet-open", "raw-open", "hardlink", "rename", "replace" };
var observations = new List<object>();
var fixtureParent = Path.GetFullPath(args.Length == 1 ? args[0] : ".");
foreach (var operation in operations)
{
    // Unique private temporary fixture under an explicitly chosen regular filesystem.
    var root = Directory.CreateDirectory(Path.Combine(fixtureParent, "fixture-" + Guid.NewGuid().ToString("N")));
    var src = Path.Combine(root.FullName, "source.md");
    var alias = Path.Combine(root.FullName, "alias.md");
    var replacement = Path.Combine(root.FullName, "replacement.md");
    try
    {
        File.WriteAllText(src, "ORIGINAL");
        File.WriteAllText(replacement, "EXTERNAL");
        string result, heldBytes;
        using (var held = File.Open(src, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
        {
            if (operation == "dotnet-open")
            {
                var app = Environment.ProcessPath ?? throw new InvalidOperationException("No application path.");
                result = Child(app, "dotnet-open", src);
            }
            else
            {
                // Raw Python OS operations intentionally do not use .NET's cooperative flock.
                var script = operation switch
                {
                    "raw-open" => "import os,sys; f=os.open(sys.argv[1],os.O_RDONLY|os.O_NONBLOCK); print(os.read(f,8).decode()); os.close(f)",
                    "hardlink" => "import os,sys; os.link(sys.argv[1],sys.argv[2]); print('success')",
                    "rename" => "import os,sys; os.rename(sys.argv[1],sys.argv[2]); print('success')",
                    "replace" => "import os,sys; os.replace(sys.argv[3],sys.argv[1]); print('success')",
                    _ => throw new InvalidOperationException()
                };
                result = Child("python3", "-c", script, src, alias, replacement);
            }
            held.Position = 0;
            var bytes = new byte[8];
            held.ReadExactly(bytes);
            heldBytes = Encoding.UTF8.GetString(bytes);
        }
        // Open surviving names only after releasing the .NET handle.
        string? sourceBytes = File.Exists(src) ? File.ReadAllText(src) : null;
        string? aliasBytes = File.Exists(alias) ? File.ReadAllText(alias) : null;
        observations.Add(new { operation, result, heldBytes, sourceBytes, aliasBytes });
        var expected = operation switch
        {
            "dotnet-open" => ("IOException", "ORIGINAL", (string?)null),
            "raw-open" => ("ORIGINAL", "ORIGINAL", (string?)null),
            "hardlink" => ("success", "ORIGINAL", "ORIGINAL"),
            "rename" => ("success", (string?)null, "ORIGINAL"),
            "replace" => ("success", "EXTERNAL", (string?)null),
            _ => throw new InvalidOperationException()
        };
        if ((result, sourceBytes, aliasBytes) != expected || heldBytes != "ORIGINAL")
            throw new InvalidOperationException($"Unexpected observed behavior: {operation}");
    }
    finally { root.Delete(recursive: true); }
}
Console.WriteLine(JsonSerializer.Serialize(observations, new JsonSerializerOptions { WriteIndented = true }));
