namespace PegasusCursor.Core;

/// <summary>
/// Hot spots das artes em coordenadas normalizadas (0..1), independentes do
/// tamanho do cursor. A seta mantem o (3,3) em 32 px do app original; a mão usa
/// a ponta do dedo estendido da arte, tambem proporcional ao canvas quadrado.
/// </summary>
public static class ArtMetrics
{
    /// <summary>Hot spot original da seta em 32 px: (3,3).</summary>
    public const double ArrowHotspotX = 3.0 / 32.0;

    public const double ArrowHotspotY = 3.0 / 32.0;

    /// <summary>Ponta do dedo indicador da mão no canvas 64x64.</summary>
    public const double HandHotspotX = 43.4 / 64.0;

    // 9.2 (em vez de 9.0) mantem o hot spot na ponta tambem aos 32 px, onde o
    // arredondamento para 4 cairia na borda semitransparente de cima.
    public const double HandHotspotY = 9.2 / 64.0;

    public static int Scale(double fraction, int size) =>
        Math.Clamp((int)Math.Round(fraction * size), 0, Math.Max(0, size - 1));
}
