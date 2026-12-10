using System.Threading;
using System.Threading.Tasks;

namespace Content.Server.Database;

public partial interface IServerDbManager
{
    /// <summary>A character's saved psionics, or null when they were never a psion.</summary>
    Task<WolfgatePsion?> GetPsionAsync(int profileId, CancellationToken cancel = default);

    /// <summary>Writes a character's psionics over what was saved. False when the character no longer exists.</summary>
    Task<bool> SavePsionAsync(WolfgatePsion psion, CancellationToken cancel = default);

    /// <summary>Forgets a character's psionics.</summary>
    Task DeletePsionAsync(int profileId, CancellationToken cancel = default);
}

public sealed partial class ServerDbManager
{
    public Task<WolfgatePsion?> GetPsionAsync(int profileId, CancellationToken cancel = default)
    {
        DbReadOpsMetric.Inc();
        return RunDbCommand(() => _db.GetPsionAsync(profileId, cancel));
    }

    public Task<bool> SavePsionAsync(WolfgatePsion psion, CancellationToken cancel = default)
    {
        DbWriteOpsMetric.Inc();
        return RunDbCommand(() => _db.SavePsionAsync(psion, cancel));
    }

    public Task DeletePsionAsync(int profileId, CancellationToken cancel = default)
    {
        DbWriteOpsMetric.Inc();
        return RunDbCommand(() => _db.DeletePsionAsync(profileId, cancel));
    }
}
