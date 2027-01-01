using System.Security.Cryptography;
using System.Text;

// Independent synthetic evidence gate, not the OpenCode runtime.
const int Limit = 16; // Demonstration-only application budget.
byte[] small = Encoding.UTF8.GetBytes("ok 😀");
byte[] full = Encoding.UTF8.GetBytes("start\n" + new string('x', 24) + "\nend");
byte[] preview = "start...end"u8.ToArray();
var root = Directory.CreateTempSubdirectory("evidence-");

try
{
    var artifact = Path.Combine(root.FullName, "output.txt");
    var corrupt = Path.Combine(root.FullName, "changed.txt");
    var obstacle = Path.Combine(root.FullName, "not-directory");
    File.WriteAllBytes(artifact, full);
    File.WriteAllBytes(corrupt, Encoding.UTF8.GetBytes("start\n" + new string('y', 24) + "\nend"));
    File.WriteAllBytes(obstacle, "file"u8.ToArray());
    try
    {
        File.WriteAllBytes(Path.Combine(obstacle, "output.txt"), full);
        throw new InvalidOperationException("unexpected save success");
    }
    catch (IOException) { }

    Check("inline-valid", Verify(false, small, null, small), ("verified-inline", 0));
    Check("inline-oversize-marked-false", Verify(false, full, null, full), ("inline-budget", 0));
    Check("inline-wrong-digest", Verify(false, "wrong"u8.ToArray(), null, small), ("digest-mismatch", 0));
    Check("metadata-missing", Verify(null, small, null, small), ("unconfirmed", 0));
    Check("save-failed-no-reference", Verify(true, preview, null, full), ("no-reference", 0));
    Check("artifact-valid", Verify(true, preview, artifact, full), ("verified-artifact", 1));
    Check("artifact-missing", Verify(true, preview, Path.Combine(root.FullName, "missing"), full), ("unavailable", 1));
    Check("artifact-changed-same-length", Verify(true, preview, corrupt, full), ("digest-mismatch", 1));
    Check("scope-denied", Verify(true, preview, artifact, full, false), ("denied", 0));
    Check("expired", Verify(true, preview, artifact, full, true, true), ("denied", 0));
    File.Delete(artifact);
    Check("artifact-deleted-after-read", Verify(true, preview, artifact, full), ("unavailable", 1));
}
finally
{
    root.Delete(recursive: true);
}

static (string Status, int Reads) Verify(bool? flag, byte[] inline, string? artifact,
    byte[] expected, bool allowed = true, bool expired = false)
{
    // Expected bytes stand for an independently trusted manifest, not tool metadata.
    if (!allowed || expired) return ("denied", 0);
    if (inline.Length > Limit) return ("inline-budget", 0);
    if (flag == false) return (Match(inline, expected) ? "verified-inline" : "digest-mismatch", 0);
    if (flag != true) return ("unconfirmed", 0);
    if (artifact is null) return ("no-reference", 0);
    try
    {
        var actual = File.ReadAllBytes(artifact);
        return (Match(actual, expected) ? "verified-artifact" : "digest-mismatch", 1);
    }
    catch (IOException) { return ("unavailable", 1); }
}

static bool Match(byte[] actual, byte[] expected) =>
    actual.Length == expected.Length && SHA256.HashData(actual).SequenceEqual(SHA256.HashData(expected));

static void Check(string name, (string Status, int Reads) actual, (string Status, int Reads) expected)
{
    if (actual != expected) throw new InvalidOperationException(name + ": " + actual);
    Console.WriteLine($"{name}|{actual.Status}|reads={actual.Reads}");
}
