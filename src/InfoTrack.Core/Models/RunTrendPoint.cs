namespace InfoTrack.Core.Models;

/// <summary>
/// One point in the run-history growth trend: how many unique firms had been seen by the end of
/// this run, and how many were newly discovered in it. Derived by replaying the append-only runs.
/// </summary>
public record RunTrendPoint(string RunId, DateTimeOffset? Date, int CumulativeFirms, int NewFirms);
