import type { Firm, ProspectReport } from "../types";

// Builds the report figures from a firm list. An optional city filter scopes the density chart.
export function deriveReport(firms: Firm[], cityFilter: Set<string> = new Set()): ProspectReport {
  const cityMap = new Map<string, Firm[]>();
  for (const f of firms) {
    const cities = new Set(
      f.branches
        .map((b) => b.location)
        .filter((loc) => cityFilter.size === 0 || cityFilter.has(loc)),
    );
    for (const city of cities) {
      (cityMap.get(city) ?? cityMap.set(city, []).get(city)!).push(f);
    }
  }
  const cityDensity = [...cityMap.entries()]
    .map(([city, fs]) => {
      const mostReviewed = fs
        .filter((f) => f.totalReviews > 0)
        .sort((a, b) => b.totalReviews - a.totalReviews)[0];
      return {
        city,
        firmCount: fs.length,
        mostReviewedFirm: mostReviewed?.name ?? null,
        mostReviewedCount: mostReviewed?.totalReviews ?? 0,
      };
    })
    .sort((a, b) => b.firmCount - a.firmCount);

  // Rating distribution buckets (labels must match RATING_COLORS keys).
  let top = 0, high = 0, mid = 0, low = 0, unrated = 0;
  for (const f of firms) {
    const r = f.averageRating;
    if (r == null) unrated++;
    else if (r >= 4.5) top++;
    else if (r >= 4.0) high++;
    else if (r >= 3.0) mid++;
    else low++;
  }
  const ratingDistribution = [
    { label: "4.5+", count: top },
    { label: "4.0–4.4", count: high },
    { label: "3.0–3.9", count: mid },
    { label: "Below 3.0", count: low },
    { label: "Unrated", count: unrated },
  ];

  // Source breakdown — firms reporting each source.
  const srcMap = new Map<string, number>();
  for (const f of firms) for (const s of f.sources) srcMap.set(s, (srcMap.get(s) ?? 0) + 1);
  const sourceBreakdown = [...srcMap.entries()]
    .map(([source, firmCount]) => ({ source, firmCount }))
    .sort((a, b) => b.firmCount - a.firmCount);

  // Coverage depth — firms by how many sources list them (scales to any number of sources;
  // "2 sources" = corroborated by both directories).
  const coverageMap = new Map<number, number>();
  for (const f of firms) coverageMap.set(f.sources.length, (coverageMap.get(f.sources.length) ?? 0) + 1);
  const sourceCoverage = [...coverageMap.entries()]
    .sort((a, b) => a[0] - b[0])
    .map(([n, count]) => ({ label: n === 1 ? "1 source" : `${n} sources`, count }));

  // Leaderboards (top 8) — reflect the filtered set.
  const topByLeadScore = [...firms]
    .sort((a, b) => b.leadScore - a.leadScore)
    .slice(0, 8)
    .map((f) => ({ name: f.name, value: Math.round(f.leadScore * 10) / 10 }));
  const topByReviews = [...firms]
    .sort((a, b) => b.totalReviews - a.totalReviews)
    .slice(0, 8)
    .map((f) => ({ name: f.name, value: f.totalReviews }));

  // Lead-score distribution (opportunity spread).
  const bands = [
    { label: "100+", test: (s: number) => s >= 100 },
    { label: "50–100", test: (s: number) => s >= 50 && s < 100 },
    { label: "25–50", test: (s: number) => s >= 25 && s < 50 },
    { label: "10–25", test: (s: number) => s >= 10 && s < 25 },
    { label: "Under 10", test: (s: number) => s < 10 },
  ];
  const leadScoreDistribution = bands.map((b) => ({
    label: b.label,
    count: firms.filter((f) => b.test(f.leadScore)).length,
  }));

  // Review-volume distribution (size / establishment spread).
  const reviewBands = [
    { label: "2,000+", test: (r: number) => r >= 2000 },
    { label: "500–2,000", test: (r: number) => r >= 500 && r < 2000 },
    { label: "100–500", test: (r: number) => r >= 100 && r < 500 },
    { label: "1–100", test: (r: number) => r >= 1 && r < 100 },
    { label: "None", test: (r: number) => r < 1 },
  ];
  const reviewsDistribution = reviewBands.map((b) => ({
    label: b.label,
    count: firms.filter((f) => b.test(f.totalReviews)).length,
  }));

  return {
    totalFirms: firms.length,
    newThisRun: firms.filter((f) => f.isNew).length,
    contactableCount: firms.filter((f) => f.isContactable).length,
    multiSourceCount: firms.filter((f) => f.sources.length > 1).length,
    cityDensity,
    ratingDistribution,
    sourceBreakdown,
    sourceCoverage,
    topByLeadScore,
    topByReviews,
    leadScoreDistribution,
    reviewsDistribution,
  };
}
