using Robust.Shared.Prototypes;

namespace Content.Shared._WG.Psionics.Lab;

/// <summary>A floor tile that lights under an Esper. Its ID is the tile's, so a mapper can add one without code.</summary>
[Prototype("wgLivingTile")]
public sealed partial class WGLivingTilePrototype : IPrototype
{
    [IdDataField]
    public string ID { get; private set; } = default!;

    /// <summary>
    /// Masks in the floor's response sheet, from the faintest answer to the one underfoot. One is enough.
    /// </summary>
    [DataField(required: true)]
    public List<string> States = new();

    /// <summary>Lights in a pool round somebody, rather than only underfoot. The sensor floor does.</summary>
    [DataField]
    public bool Pool;

    /// <summary>How strongly it lights what stands on it.</summary>
    [DataField]
    public float Shed = 0.6f;
}
