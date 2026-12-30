using Robust.Shared.Serialization.TypeSerializers.Implementations.Custom;

namespace Content.Server._WG.Psionics.Machines;

/// <summary>A machine whose power has been killed. Whatever was turned off comes back when the time is up or this is removed.</summary>
[RegisterComponent, AutoGenerateComponentPause]
[Access(typeof(WGPsionicMachinesSystem))]
public sealed partial class WGPsionicSnuffedComponent : Component
{
    [DataField(customTypeSerializer: typeof(TimeOffsetSerializer)), AutoPausedField]
    public TimeSpan Until;

    /// <summary>What was turned off, and so what to bring back.</summary>
    [DataField]
    public WGPsionicDeadParts Parts;
}

/// <summary>The parts of a machine that can be killed.</summary>
[Flags]
public enum WGPsionicDeadParts : byte
{
    None = 0,
    /// <summary>Its power receiver: lights, doors, consoles, turrets, thrusters, shields.</summary>
    Receiver = 1 << 0,
    Camera = 1 << 1,
    /// <summary>Sends and hears nothing.</summary>
    Radio = 1 << 2,
    /// <summary>A powered implant, seized as an EMP seizes it.</summary>
    Implant = 1 << 3,
}
