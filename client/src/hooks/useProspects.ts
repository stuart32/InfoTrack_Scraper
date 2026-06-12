import { useEffect, useMemo, useState } from "react";
import type { Firm } from "../types";
import { cap, firmUid } from "../lib/format";

export type SortKey = "name" | "branches" | "rating" | "reviews" | "leadScore";
export type SortDir = "asc" | "desc";

const PAGE_SIZE = 200;

export interface ActiveFilter {
  key: string;
  label: string;
  clear: () => void;
}

export function useProspects(firms: Firm[], hiddenUids: Set<string>) {
  const [filterText, setFilterText] = useState("");
  const [filterSource, setFilterSource] = useState("all");
  const [filterCities, setFilterCities] = useState<Set<string>>(new Set()); // empty = all cities
  const [fNew, setFNew] = useState(false);
  const [showHidden, setShowHidden] = useState(false); // false = exclude hidden; true = show ONLY hidden
  const [sortKey, setSortKey] = useState<SortKey>("leadScore");
  const [sortDir, setSortDir] = useState<SortDir>("desc");
  const [expanded, setExpanded] = useState<Set<string>>(new Set());
  const [selected, setSelected] = useState<Set<string>>(new Set()); // transient multi-select
  const [page, setPage] = useState(0); // 0-indexed table page

  // Drop stale selections when the dataset changes.
  useEffect(() => setSelected(new Set()), [firms]);

  // Rank by lead score across the FULL dataset — stable regardless of sort/filter.
  // Keyed by firmUid (firmKey is not unique across name-variant firms).
  const rankMap = useMemo(() => {
    const m = new Map<string, number>();
    [...firms]
      .sort((a, b) => b.leadScore - a.leadScore)
      .forEach((f, i) => m.set(firmUid(f), i + 1));
    return m;
  }, [firms]);

  const filtered = useMemo(() => {
    const q = filterText.trim().toLowerCase();
    return firms.filter((f) => {
      // Hidden firms are excluded by default; the "Hidden" toggle shows only them.
      if (hiddenUids.has(firmUid(f)) !== showHidden) return false;
      if (q && !f.name.toLowerCase().includes(q)) return false;
      if (filterSource !== "all" && !f.sources.includes(filterSource)) return false;
      if (filterCities.size > 0 && !f.branches.some((b) => filterCities.has(b.location))) return false;
      if (fNew && !f.isNew) return false;
      return true;
    });
  }, [firms, hiddenUids, showHidden, filterText, filterSource, filterCities, fNew]);

  const rows = useMemo(() => {
    const dir = sortDir === "asc" ? 1 : -1;
    const val = (f: Firm): number | string => {
      switch (sortKey) {
        case "name": return f.name.toLowerCase();
        case "branches": return f.branchCount;
        case "rating": return f.averageRating ?? -1;
        case "reviews": return f.totalReviews;
        default: return f.leadScore;
      }
    };
    return [...filtered].sort((a, b) => {
      const va = val(a), vb = val(b);
      if (va < vb) return -1 * dir;
      if (va > vb) return 1 * dir;
      return 0;
    });
  }, [filtered, sortKey, sortDir]);

  // Pagination — the table renders one page (200) at a time; there can be thousands of rows.
  const pageCount = Math.max(1, Math.ceil(rows.length / PAGE_SIZE));
  const safePage = Math.min(page, pageCount - 1);
  useEffect(() => setPage(0), [rows]); // jump back to page 1 whenever the result set changes
  const pageRows = useMemo(
    () => rows.slice(safePage * PAGE_SIZE, safePage * PAGE_SIZE + PAGE_SIZE),
    [rows, safePage],
  );

  function setSort(key: SortKey) {
    if (key === sortKey) {
      setSortDir((d) => (d === "asc" ? "desc" : "asc"));
    } else {
      setSortKey(key);
      setSortDir(key === "name" ? "asc" : "desc");
    }
  }

  function toggleExpand(firmKey: string) {
    setExpanded((prev) => {
      const next = new Set(prev);
      if (next.has(firmKey)) next.delete(firmKey);
      else next.add(firmKey);
      return next;
    });
  }

  function toggleSelect(uid: string) {
    setSelected((prev) => {
      const next = new Set(prev);
      if (next.has(uid)) next.delete(uid);
      else next.add(uid);
      return next;
    });
  }
  function setSelection(uids: string[]) {
    setSelected(new Set(uids));
  }
  function clearSelection() {
    setSelected(new Set());
  }

  function toggleCity(city: string) {
    setFilterCities((prev) => {
      const next = new Set(prev);
      if (next.has(city)) next.delete(city);
      else next.add(city);
      return next;
    });
  }

  function clearFilters() {
    setFilterText(""); setFilterSource("all"); setFilterCities(new Set());
    setFNew(false);
  }

  const activeFilters: ActiveFilter[] = [];
  if (filterText.trim())
    activeFilters.push({ key: "text", label: `“${filterText.trim()}”`, clear: () => setFilterText("") });
  if (filterSource !== "all")
    activeFilters.push({ key: "source", label: `Source: ${filterSource}`, clear: () => setFilterSource("all") });
  for (const c of filterCities)
    activeFilters.push({ key: `city:${c}`, label: `City: ${cap(c)}`, clear: () => toggleCity(c) });
  if (fNew) activeFilters.push({ key: "new", label: "New only", clear: () => setFNew(false) });
  if (showHidden) activeFilters.push({ key: "hidden", label: "Hidden only", clear: () => setShowHidden(false) });

  // The addressable universe for "Showing X of Y": non-hidden firms (or hidden, in hidden view).
  const universe = useMemo(
    () => firms.filter((f) => hiddenUids.has(firmUid(f)) === showHidden).length,
    [firms, hiddenUids, showHidden],
  );

  return {
    // state
    filterText, setFilterText,
    filterSource, setFilterSource,
    filterCities, toggleCity, clearCities: () => setFilterCities(new Set()),
    fNew, toggleNew: () => setFNew((v) => !v),
    showHidden, toggleHidden: () => setShowHidden((v) => !v),
    sortKey, sortDir, setSort,
    expanded, toggleExpand,
    selected, toggleSelect, setSelection, clearSelection,
    clearFilters,
    activeFilters,
    // derived
    rankMap, rows, filtered, pageRows,
    page: safePage, pageCount, pageSize: PAGE_SIZE,
    prevPage: () => setPage((p) => Math.max(0, p - 1)),
    nextPage: () => setPage((p) => Math.min(pageCount - 1, p + 1)),
    pageStart: rows.length === 0 ? 0 : safePage * PAGE_SIZE + 1,
    pageEnd: Math.min(rows.length, safePage * PAGE_SIZE + PAGE_SIZE),
    hiddenCount: hiddenUids.size,
    showingCount: filtered.length,
    totalCount: universe,
  };
}

export type ProspectView = ReturnType<typeof useProspects>;
