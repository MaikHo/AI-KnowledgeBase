using System.Text.Json;
using UglyToad.PdfPig;
using UglyToad.PdfPig.DocumentLayoutAnalysis.TextExtractor;

if (args.Length != 1)
{
    Console.Error.WriteLine("Genau einen Pfad zur Test-PDF angeben.");
    return 2;
}

using var document = PdfDocument.Open(args[0]);
var pages = document.GetPages().Select(page =>
{
    var rectangles = page.GetImages().Select(image => image.BoundingBox).ToArray();
    // In dieser achsenparallelen Fixture liegen alle Bilder innerhalb der Seite.
    // Kein Maß für sichtbare Abdeckung in beliebigen PDFs.
    var fraction = rectangles.Select(r => r.Width * r.Height / (page.Width * page.Height))
        .DefaultIfEmpty(0d).Max();
    return new
    {
        Number = page.Number,
        Text = ContentOrderTextExtractor.GetText(page).Trim(),
        ImageCount = rectangles.Length,
        LargestImageFraction = fraction,
    };
}).ToArray();
Console.WriteLine(JsonSerializer.Serialize(pages));
return 0;

