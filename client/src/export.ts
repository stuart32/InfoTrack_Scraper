import type { Firm } from "./types";

// Exports one CSV row per branch for the filtered firms (and, when a city filter is set,
// only branches in those cities).
export function exportBranchesToCsv(
  firms: Firm[],
  filterCities: Set<string>,
  runId: string,
) {
  const headers = [
    "BranchKey", "FirmKey", "FirmName", "Website",
    "City", "Address", "Postcode", "Phone",
    "Rating", "ReviewCount",
    "Sources", "SourceCount",
  ];

  const lines = [headers.map(esc).join(",")];
  for (const f of firms) {
    for (const b of f.branches) {
      if (filterCities.size && !filterCities.has(b.location)) continue;
      lines.push([
        b.branchKey,
        f.firmKey,
        f.name,
        f.website ?? "",
        b.location,
        b.address,
        b.postcode ?? "",
        b.phone ?? "",
        b.rating == null ? "" : b.rating.toFixed(1),
        b.reviewCount ?? "",
        b.sources.join("; "),
        b.sources.length,
      ].map(esc).join(","));
    }
  }

  // BOM prefix so Excel auto-detects UTF-8
  const blob = new Blob(["﻿" + lines.join("\r\n")], { type: "text/csv;charset=utf-8;" });
  const url = URL.createObjectURL(blob);
  const link = document.createElement("a");
  link.href = url;
  link.download = `infotrack-branches-${runId}.csv`;
  link.click();
  URL.revokeObjectURL(url);
}

function esc(value: unknown): string {
  const s = value == null ? "" : String(value);
  return `"${s.replace(/"/g, '""')}"`;
}
