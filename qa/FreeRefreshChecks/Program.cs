using ServiceLib;
using ServiceLib.Handler;
using ServiceLib.Helper;
using ServiceLib.Models.Entities;
using ServiceLib.Enums;

var db = SQLiteHelper.Instance;
db.CreateTable<ProfileItem>();
var free = Global.FreeSubscriptionId;
var other = "qa-personal";
ProfileItem Row(string group, int n) => new() { IndexId = Guid.NewGuid().ToString("N"), Subid = group, Remarks = $"server-{n}", IsSub = true };
async Task<List<ProfileItem>> Read(string group) => await db.TableAsync<ProfileItem>().Where(p => p.Subid == group).ToListAsync();
void Assert(bool condition, string label) { if (!condition) throw new Exception(label); Console.WriteLine("PASS " + label); }
try
{
    await db.ExecuteAsync("DELETE FROM ProfileItem");
    await db.InsertAllAsync(Enumerable.Range(0, 7).Select(n => Row(free, n)).ToList());
    await db.InsertAsync(Row(other, 1));
    // Reproduce an existing duplicated database, then three successful refreshes.
    await db.InsertAllAsync(Enumerable.Range(0, 14).Select(n => Row(free, n)).ToList());
    foreach (var expected in new[] { 7, 7, 7, 5 })
    {
        var previous = await Read(free);
        var fresh = Enumerable.Range(0, expected).Select(n => Row(free, n)).ToList();
        await db.InsertAllAsync(fresh);
        await FreeSubscription.RemovePreviousProfilesAsync(previous.Concat(await Read(other)));
        var remaining = await Read(free);
        Assert(remaining.Count == expected && remaining.Select(p => p.IndexId).ToHashSet().SetEquals(fresh.Select(p => p.IndexId)), $"refresh retains exactly {expected} fresh profiles");
        Assert((await Read(other)).Count == 1, "personal group untouched");
    }
    Assert(FreeSubscription.BlocksExport(free), "free protection remains enabled");
    Assert(!FreeSubscription.IsExplicitlyEmptyFeed(null) && !FreeSubscription.IsExplicitlyEmptyFeed("<html>error</html>"), "failure not treated as explicit empty");
}
finally { await db.ExecuteAsync("DELETE FROM ProfileItem"); }
