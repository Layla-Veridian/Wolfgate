using Robust.Shared.GameStates;

namespace Content.Shared._WG.Wolfmed.Body;

/// <summary>
/// Bio-synthetic tissue: a part or organ grown to adapt to any host, as its description says. On the Shitmed and
/// Avali bio-synthetic parts and organs. Wolfmed itself reads nothing off it; a species that rejects foreign flesh
/// (the Moyo, WGMoyoRejectionSystem) spares what carries it.
/// </summary>
[RegisterComponent, NetworkedComponent]
public sealed partial class WolfmedBioSyntheticComponent : Component;
