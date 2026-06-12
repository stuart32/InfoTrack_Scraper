import type { ProspectView, SortKey } from "../hooks/useProspects";
import { cap, firmUid, fmtNum, sourceShort } from "../lib/format";

interface Props {
  view: ProspectView;
  onBulkAction: () => void;
}

const searchUrl = (name: string) =>
  "https://www.google.com/search?q=" + encodeURIComponent(name + " conveyancing solicitors");
const mapsUrl = (q: string) =>
  "https://www.google.com/maps/search/?api=1&query=" + encodeURIComponent(q);

export function ProspectTable({ view, onBulkAction }: Props) {
  const arrow = (k: SortKey) =>
    view.sortKey === k ? (view.sortDir === "desc" ? " ↓" : " ↑") : "";

  const visibleUids = view.pageRows.map(firmUid);
  const allSelected = visibleUids.length > 0 && visibleUids.every((u) => view.selected.has(u));
  const toggleSelectAll = () =>
    view.setSelection(allSelected ? [] : visibleUids);

  return (
    <section className="card table-card">
      <div className="table-sticky">
        {view.selected.size > 0 && (
          <div className="bulk-bar">
            <span className="bulk-count">{view.selected.size} selected</span>
            <button className="bulk-action" onClick={onBulkAction}>
              {view.showHidden ? "Unhide" : "Hide"} {view.selected.size}
            </button>
            <button className="bulk-clear" onClick={view.clearSelection}>Clear selection</button>
          </div>
        )}

        {/* Column header */}
        <div className="table-grid table-header">
          <label className="col select-cell">
            <input type="checkbox" checked={allSelected} onChange={toggleSelectAll} aria-label="Select all" />
          </label>
          <div className="col left">#</div>
          <button className="col left" onClick={() => view.setSort("name")}>Firm{arrow("name")}</button>
          <button className="col right" onClick={() => view.setSort("branches")}>Branches{arrow("branches")}</button>
          <button className="col right" onClick={() => view.setSort("rating")}>Avg rating{arrow("rating")}</button>
          <button className="col right" onClick={() => view.setSort("reviews")}>Reviews{arrow("reviews")}</button>
          <button className="col right lead" onClick={() => view.setSort("leadScore")}>Lead score{arrow("leadScore")}</button>
        </div>
      </div>

      {/* Rows */}
      <div className="rows-wrap">
        {view.pageRows.map((f) => {
          const uid = firmUid(f);
          const rank = view.rankMap.get(uid);
          const expanded = view.expanded.has(uid);
          return (
            <div className="firm-block" key={uid}>
              <div
                role="button"
                tabIndex={0}
                className={`table-grid firm-row ${expanded ? "expanded" : ""}`}
                onClick={() => view.toggleExpand(uid)}
                onKeyDown={(e) => {
                  if (e.key === "Enter" || e.key === " ") { e.preventDefault(); view.toggleExpand(uid); }
                }}
              >
                <label className="select-cell" onClick={(e) => e.stopPropagation()}>
                  <input
                    type="checkbox"
                    checked={view.selected.has(uid)}
                    onChange={() => view.toggleSelect(uid)}
                    aria-label={`Select ${f.name}`}
                  />
                </label>
                <div className="rank-cell">
                  <span className={`caret ${expanded ? "open" : ""}`}>▶</span>
                  <span className="rank">{rank}</span>
                </div>
                <div className="firm-cell">
                  <span className="firm-name">{f.name}</span>
                  {f.isNew && <span className="tag-new">NEW</span>}
                  {f.website ? (
                    <a className="firm-link web" href={f.website} target="_blank" rel="noopener noreferrer"
                       onClick={(e) => e.stopPropagation()}>website ↗</a>
                  ) : (
                    <a className="firm-link search" href={searchUrl(f.name)} target="_blank" rel="noopener noreferrer"
                       onClick={(e) => e.stopPropagation()}>search ↗</a>
                  )}
                </div>
                <div className="num-cell">{f.branchCount}</div>
                <div className="num-cell" style={{ color: f.averageRating == null ? "#b3bac6" : "#1a2230" }}>
                  {f.averageRating == null ? "—" : f.averageRating.toFixed(1)}
                </div>
                <div className="num-cell reviews-cell">{fmtNum(f.totalReviews)}</div>
                <div className="lead-cell">
                  <span className="lead-score">{f.leadScore.toFixed(1)}</span>
                </div>
              </div>

              {expanded && (() => {
                // Scope the drill-down to the filtered cities so it matches the search.
                const cities = view.filterCities;
                const shownBranches = cities.size === 0
                  ? f.branches
                  : f.branches.filter((b) => cities.has(b.location));
                const eyebrow = cities.size === 0
                  ? `${f.branchCount} branches`
                  : `${shownBranches.length} of ${f.branchCount} branch${f.branchCount === 1 ? "" : "es"} in selected cities`;
                return (
                <div className="branch-detail">
                  <div className="eyebrow branch-eyebrow">{eyebrow}</div>
                  <div className="branch-list">
                    {shownBranches.map((b) => {
                      const addressLine = b.postcode && !b.address.includes(b.postcode)
                        ? `${b.address}, ${b.postcode}` : b.address;
                      return (
                        <div className="branch-row" key={b.branchKey}>
                          <div className="branch-loc">{cap(b.location)}</div>
                          <div className="branch-addr">
                            <a href={mapsUrl(`${b.address} ${b.postcode ?? ""}`)} target="_blank" rel="noopener noreferrer">
                              {addressLine} ↗
                            </a>
                          </div>
                          <div className="branch-phone">
                            {b.phone
                              ? <a href={`tel:${b.phone.replace(/\s/g, "")}`}>{b.phone}</a>
                              : <span className="none">no phone</span>}
                          </div>
                          <div className="branch-rating">
                            {b.rating != null
                              ? <span>★ {b.rating.toFixed(1)} · {fmtNum(b.reviewCount)}</span>
                              : <span className="none">unrated</span>}
                          </div>
                          <div className="branch-source">
                            {(b.sources?.length ? b.sources : [b.source]).map((s) => (
                              <span key={s}>{sourceShort(s)}</span>
                            ))}
                          </div>
                        </div>
                      );
                    })}
                  </div>
                </div>
                );
              })()}
            </div>
          );
        })}

        {view.rows.length === 0 && (
          <div className="empty-state">No firms match these filters.</div>
        )}
      </div>

      {view.pageCount > 1 && (
        <div className="pager">
          <span className="pager-info">{view.pageStart}–{view.pageEnd} of {fmtNum(view.rows.length)}</span>
          <div className="pager-controls">
            <button className="pager-btn" onClick={view.prevPage} disabled={view.page === 0}>← Prev</button>
            <span className="pager-page">Page {view.page + 1} of {view.pageCount}</span>
            <button className="pager-btn" onClick={view.nextPage} disabled={view.page >= view.pageCount - 1}>Next →</button>
          </div>
        </div>
      )}
    </section>
  );
}
