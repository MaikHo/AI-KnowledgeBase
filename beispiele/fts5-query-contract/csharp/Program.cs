using System.Text.Json;
using Microsoft.Data.Sqlite;

// Synthetic document rows, no real access grants or backend data.
var cases = JsonSerializer.Deserialize<Case[]>(File.ReadAllText(args.Single()),
    new JsonSerializerOptions { PropertyNameCaseInsensitive = true })!;
using var db = new SqliteConnection("Data Source=:memory:"); db.Open();
using (var create = db.CreateCommand())
{
    create.CommandText = "CREATE VIRTUAL TABLE ft USING fts5(title, body, tokenize=unicode61)";
    create.ExecuteNonQuery();
}
(string Title, string Body)[] rows = [("orchid","plain"),("cedar","plain"),("orchid","orchid OR cedar"),
    ("plain","title orchid"),("plain","orchid"),("orchard","plain"),("ERR-17","plain"),
    ("ERR 17","plain"),("alpha\"beta","plain"),("alpha beta","plain")];
using (var add = db.CreateCommand())
{
    add.CommandText = "INSERT INTO ft(rowid,title,body) VALUES($id,$title,$body)";
    var id = add.Parameters.Add("$id",SqliteType.Integer);
    var title = add.Parameters.Add("$title",SqliteType.Text);
    var body = add.Parameters.Add("$body",SqliteType.Text);
    for (int i=0;i<rows.Length;i++) { id.Value=i+1; title.Value=rows[i].Title; body.Value=rows[i].Body; add.ExecuteNonQuery(); }
}
foreach (var entry in cases)
{
    var value = entry.Literal ? "\"" + entry.Input.Replace("\"", "\"\"") + "\"" : entry.Input;
    using var command = db.CreateCommand();
    command.CommandText = "SELECT rowid FROM ft WHERE ft MATCH $q ORDER BY rowid";
    command.Parameters.AddWithValue("$q",value);
    string actual;
    try
    {
        using var reader = command.ExecuteReader();
        var ids = new List<long>(); while (reader.Read()) ids.Add(reader.GetInt64(0));
        actual = string.Join(',',ids);
    }
    catch (SqliteException ex) when (ex.SqliteErrorCode == 1) { actual = "SQLITE_ERROR"; }
    if (actual != entry.Expected) throw new InvalidOperationException($"{entry.Name}: expected {entry.Expected}, actual {actual}");
    Console.WriteLine($"{entry.Name}: {(actual.Length==0?"<empty>":actual)}");
}
using var count = db.CreateCommand(); count.CommandText="SELECT count(*) FROM ft";
if (Convert.ToInt64(count.ExecuteScalar()) != rows.Length) throw new InvalidOperationException("Unexpected mutation");
Console.WriteLine($"{cases.Length}/{cases.Length} passed");
Console.Error.WriteLine($"SQLite {db.ServerVersion}");
public sealed record Case(string Name,string Input,bool Literal,string Expected);
