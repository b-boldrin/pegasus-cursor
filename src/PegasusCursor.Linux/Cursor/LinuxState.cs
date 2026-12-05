namespace PegasusCursor.Linux;

/// <summary>Estado do tema no Linux: tema anterior, slot atual e se fomos nos que aplicamos.</summary>
internal sealed class LinuxState
{
    public string? PreviousTheme { get; set; }

    public int Slot { get; set; }

    public bool AppliedByUs { get; set; }

    public string? CurrentTheme { get; set; }
}
