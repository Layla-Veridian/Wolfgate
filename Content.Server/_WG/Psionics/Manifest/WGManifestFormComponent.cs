namespace Content.Server._WG.Psionics.Manifest;

/// <summary>Only the server creates projections. A hand removal retires the item even if it enters another container.</summary>
[RegisterComponent]
public sealed partial class WGManifestFormComponent : Component
{
    [DataField]
    public EntityUid? OwnerPsion;

    public bool Reshaping;
}
