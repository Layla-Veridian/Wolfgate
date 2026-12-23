using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;

namespace Content.Server.Database;

public abstract partial class ServerDbBase
{
    public async Task<WolfgatePsion?> GetPsionAsync(int profileId, CancellationToken cancel = default)
    {
        await using var db = await GetDb(cancel);
        return await db.DbContext.WolfgatePsion.AsNoTracking().SingleOrDefaultAsync(p => p.ProfileId == profileId, cancel);
    }

    /// <summary>Writes a character's psionics over what was saved. False when the character no longer exists.</summary>
    public async Task<bool> SavePsionAsync(WolfgatePsion psion, CancellationToken cancel = default)
    {
        await using var db = await GetDb(cancel);
        var ctx = db.DbContext;

        var row = await ctx.WolfgatePsion.SingleOrDefaultAsync(p => p.ProfileId == psion.ProfileId, cancel);
        if (row == null)
        {
            if (!await ctx.Profile.AnyAsync(p => p.Id == psion.ProfileId, cancel))
                return false;

            row = new WolfgatePsion { ProfileId = psion.ProfileId };
            ctx.WolfgatePsion.Add(row);
        }

        row.Rank = psion.Rank;
        row.PrimaryDiscipline = psion.PrimaryDiscipline;
        row.SecondaryDiscipline = psion.SecondaryDiscipline;
        row.Affinity = psion.Affinity;
        row.Experience = psion.Experience;
        row.Colour = psion.Colour;
        row.Keystones = psion.Keystones;
        row.UndercurrentBarred = psion.UndercurrentBarred;
        await ctx.SaveChangesAsync(cancel);
        return true;
    }

    public async Task DeletePsionAsync(int profileId, CancellationToken cancel = default)
    {
        await using var db = await GetDb(cancel);
        await db.DbContext.WolfgatePsion.Where(p => p.ProfileId == profileId).ExecuteDeleteAsync(cancel);
    }
}
