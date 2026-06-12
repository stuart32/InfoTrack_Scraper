import { useState } from "react";
import type { Firm } from "../types";
import type { ProspectView } from "../hooks/useProspects";
import { cap, sourceLabel } from "../lib/format";

interface Props {
  firms: Firm[];
  view: ProspectView;
}

// Top-level filters — drive BOTH the prospect table and the insight charts.
export function FilterBar({ firms, view }: Props) {
  const sources = Array.from(new Set(firms.flatMap((f) => f.sources)));
  // Cities present in the data — so any scraped city (incl. custom-added) appears automatically.
  const cityOptions = Array.from(new Set(firms.flatMap((f) => f.branches.map((b) => b.location)))).sort();
  const [cityOpen, setCityOpen] = useState(false);

  const cityCount = view.filterCities.size;
  const cityLabel = cityCount === 0
    ? "All cities"
    : cityCount === 1
      ? cap([...view.filterCities][0])
      : `${cityCount} cities`;

  return (
    <section className="card filter-panel">
      <div className="filter-bar">
        <div className="search-wrap">
          <span className="search-icon">⌕</span>
          <input
            className="search-input"
            value={view.filterText}
            onChange={(e) => view.setFilterText(e.target.value)}
            placeholder="Search firms…"
          />
        </div>

        <select className="app-select" value={view.filterSource} onChange={(e) => view.setFilterSource(e.target.value)}>
          <option value="all">All sources</option>
          {sources.map((s) => (
            <option key={s} value={s}>{sourceLabel(s)}</option>
          ))}
        </select>

        <div className="city-picker">
          <button
            className={`btn-toggle ${cityCount > 0 ? "active" : ""}`}
            onClick={() => setCityOpen((v) => !v)}
          >
            {cityLabel} <span className="caret-down">▾</span>
          </button>
          {cityOpen && (
            <>
              <div className="city-popover-overlay" onClick={() => setCityOpen(false)} />
              <div className="city-popover">
                <div className="eyebrow city-popover-title">Filter by city</div>
                <label className="city-check master">
                  <input type="checkbox" checked={cityCount === 0} onChange={view.clearCities} />
                  <span>All cities</span>
                </label>
                {cityOptions.map((c) => (
                  <label className="city-check" key={c}>
                    <input
                      type="checkbox"
                      checked={view.filterCities.has(c)}
                      onChange={() => view.toggleCity(c)}
                    />
                    <span>{cap(c)}</span>
                  </label>
                ))}
              </div>
            </>
          )}
        </div>

        <button className={`btn-toggle ${view.fNew ? "active" : ""}`} onClick={view.toggleNew}>NEW</button>
        <button
          className={`btn-toggle ${view.showHidden ? "active" : ""}`}
          onClick={view.toggleHidden}
          title="Show firms you've hidden (e.g. existing customers)"
        >
          Hidden{view.hiddenCount > 0 ? ` · ${view.hiddenCount}` : ""}
        </button>

        <div className="spacer" />
        <div className="showing-count">
          Showing <strong>{view.showingCount}</strong> of {view.totalCount}
        </div>
      </div>

      {view.activeFilters.length > 0 && (
        <div className="chips-row">
          <span className="eyebrow">Active</span>
          {view.activeFilters.map((af) => (
            <span className="chip" key={af.key}>
              {af.label}
              <button className="chip-remove" onClick={af.clear}>✕</button>
            </span>
          ))}
          <button className="clear-all" onClick={view.clearFilters}>Clear all</button>
        </div>
      )}
    </section>
  );
}
