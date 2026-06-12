using InfoTrack.Core.Interfaces;
using InfoTrack.Core.Models;
using InfoTrack.Core.Services;

namespace InfoTrack.Infrastructure.Services;

/// <summary>
/// Derives the firm-growth trend over run history. Replays the append-only runs oldest→newest,
/// accumulating unique firms by normalised name (the same identity <see cref="FirmDeriver"/> groups
/// on), so each point reports the cumulative firm count and how many were new that run.
/// Pure function over stored runs — no store/network access.
/// </summary>
public class RunTrendDeriver
{
    public IReadOnlyList<RunTrendPoint> Derive(IReadOnlyList<StoredRun> runs)
    {
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var points = new List<RunTrendPoint>(runs.Count);

        foreach (var stored in runs) // oldest → newest (store order)
        {
            var newFirms = 0;
            foreach (var listing in stored.Listings)
            {
                var name = FirmNameNormaliser.Normalise(listing.Name);
                if (string.IsNullOrEmpty(name)) continue;
                if (seen.Add(name)) newFirms++;
            }
            points.Add(new RunTrendPoint(stored.Run.Id, stored.Run.CompletedAt, seen.Count, newFirms));
        }

        return points;
    }
}
