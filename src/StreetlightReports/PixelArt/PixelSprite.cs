using System.Globalization;
using System.Text;

namespace StreetlightReports.PixelArt;

/// <summary>One colour in the palette. Opacity below 1 is used for light and glow.</summary>
public sealed record Ink(string Name, string Hex, double Opacity = 1);

/// <summary>One layer of a picture, written as rows of characters. Later layers are drawn on top.</summary>
public sealed record SpriteLayer(string Name, string Art);

/// <summary>
/// A picture made of square pixels, turned into SVG once when the app starts.
/// Each colour becomes a single &lt;path&gt; made of horizontal runs of pixels, so even the
/// large hero image is a few dozen elements and costs nothing to render per request.
/// </summary>
public sealed class PixelSprite
{
    public PixelSprite(string name, IReadOnlyDictionary<char, Ink> palette, char? background, IReadOnlyList<SpriteLayer> layers)
    {
        Name = name;
        var grids = layers.Select(layer => (layer.Name, Rows: SplitRows(layer.Art))).ToList();
        Width = grids[0].Rows[0].Length;
        Height = grids[0].Rows.Length;

        var svg = new StringBuilder();

        // A single rectangle for the background colour, instead of hundreds of sky pixels.
        if (background is char backgroundSymbol)
        {
            var ink = palette[backgroundSymbol];
            svg.Append(CultureInfo.InvariantCulture,
                $"""<rect class="px-{ink.Name}" fill="{ink.Hex}" width="{Width}" height="{Height}"/>""");
        }

        foreach (var (layerName, rows) in grids)
        {
            if (rows.Length != Height || rows.Any(row => row.Length != Width))
            {
                throw new InvalidOperationException(
                    $"Every row of sprite '{name}' (layer '{layerName}') must be {Width} characters, with {Height} rows.");
            }

            svg.Append($"""<g class="layer-{layerName}">""");
            foreach (var (symbol, pathData) in TraceRuns(rows, background))
            {
                if (!palette.TryGetValue(symbol, out var ink))
                {
                    throw new InvalidOperationException($"Sprite '{name}' uses '{symbol}', which is not in the palette.");
                }

                var opacity = ink.Opacity < 1
                    ? string.Create(CultureInfo.InvariantCulture, $" fill-opacity=\"{ink.Opacity}\"")
                    : "";
                svg.Append($"""<path class="px-{ink.Name}" fill="{ink.Hex}"{opacity} d="{pathData}"/>""");
            }

            svg.Append("</g>");
        }

        Markup = svg.ToString();
    }

    public string Name { get; }

    public int Width { get; }

    public int Height { get; }

    /// <summary>The SVG elements that go inside the &lt;svg&gt; tag.</summary>
    public string Markup { get; }

    private static string[] SplitRows(string art) =>
        art.Split('\n', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);

    /// <summary>
    /// Finds runs of the same character in each row and describes each run as a rectangle
    /// one pixel high: "M x y h width v 1 h -width z" in SVG path language.
    /// </summary>
    private static IEnumerable<(char Symbol, string PathData)> TraceRuns(string[] rows, char? skip)
    {
        var paths = new Dictionary<char, StringBuilder>();

        for (var y = 0; y < rows.Length; y++)
        {
            var row = rows[y];
            var x = 0;
            while (x < row.Length)
            {
                var symbol = row[x];
                var start = x;
                while (x < row.Length && row[x] == symbol)
                {
                    x++;
                }

                if (symbol == '.' || symbol == skip)
                {
                    continue;
                }

                if (!paths.TryGetValue(symbol, out var path))
                {
                    paths[symbol] = path = new StringBuilder();
                }

                path.Append(CultureInfo.InvariantCulture, $"M{start} {y}h{x - start}v1h-{x - start}z");
            }
        }

        return paths.Select(pair => (pair.Key, pair.Value.ToString()));
    }
}
