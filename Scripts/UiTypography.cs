using Godot;

internal static class UiTypography
{
    private static readonly long WeightAxis = TextServerManager.GetPrimaryInterface().NameToTag("wght");
    private static readonly FontFile Inter = Load("Inter");
    internal static Theme Interface { get; } = new()
    {
        DefaultFont = new FontVariation
        {
            BaseFont = Inter,
            VariationOpentype = new Godot.Collections.Dictionary { [WeightAxis] = 600 }
        }
    };
    internal static Font Display { get; } = new FontVariation
    {
        BaseFont = Load("Cinzel"),
        VariationOpentype = new Godot.Collections.Dictionary { [WeightAxis] = 800 }
    };
    internal static Font Numbers { get; } = new FontVariation
    {
        BaseFont = Inter,
        VariationOpentype = new Godot.Collections.Dictionary { [WeightAxis] = 750 },
        OpentypeFeatures = new Godot.Collections.Dictionary { [TextServerManager.GetPrimaryInterface().NameToTag("tnum")] = 1 }
    };

    private static FontFile Load(string family)
    {
        using var stream = typeof(UiTypography).Assembly.GetManifestResourceStream($"Deckfinity.Assets.Typography.{family}.ttf");
        var data = new byte[stream.Length];
        stream.ReadExactly(data);
        return new FontFile { Data = data };
    }
}
