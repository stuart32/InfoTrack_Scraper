import { useState } from "react";
import { cap, normaliseCity } from "../lib/format";
import type { useCities } from "../hooks/useCities";

interface Props {
  cities: ReturnType<typeof useCities>;
  scrapeCities: Set<string>;
  setScrapeCities: (next: Set<string>) => void;
  scraping: boolean;
  onScrape: () => void;
  onExport: () => void;
}

export function ScrapeControls({ cities, scrapeCities, setScrapeCities, scraping, onScrape, onExport }: Props) {
  const [open, setOpen] = useState(false);
  const [newCity, setNewCity] = useState("");

  const all = scrapeCities.size === cities.all.length;
  const ordered = cities.all.filter((c) => scrapeCities.has(c));
  const n = ordered.length;

  const countLabel = all ? "All cities" : n === 0 ? "Select cities" : `${n} cities`;
  const summary = all
    ? `All ${cities.all.length} cities`
    : n === 0
      ? "No locations selected"
      : ordered.slice(0, 3).map(cap).join(", ") + (n > 3 ? ` +${n - 3} more` : "");

  function toggleCity(city: string) {
    const next = new Set(scrapeCities);
    if (next.has(city)) next.delete(city);
    else next.add(city);
    setScrapeCities(next);
  }
  function toggleAll() {
    setScrapeCities(all ? new Set() : new Set(cities.all));
  }
  function addCity() {
    const c = normaliseCity(newCity);
    if (!c) return;
    cities.add(c); // persists to the list (no-op if already present)
    setScrapeCities(new Set([...scrapeCities, c])); // select it for the next scrape
    setNewCity("");
  }
  function removeCity(city: string) {
    cities.remove(city);
    const next = new Set(scrapeCities);
    next.delete(city);
    setScrapeCities(next);
  }

  return (
    <section className="card controls-card">
      <div className="next-scrape">
        <span className="eyebrow">Next scrape</span>
        <span className="next-scrape-summary">{summary}</span>
      </div>

      <div className="controls-actions">
        <div className="city-picker">
          <button className={`btn btn-secondary ${open ? "open" : ""}`} onClick={() => setOpen((v) => !v)}>
            <span>{countLabel}</span>
            <span className="caret-down">▾</span>
          </button>
          {open && (
            <>
              <div className="city-popover-overlay" onClick={() => setOpen(false)} />
              <div className="city-popover">
                <div className="eyebrow city-popover-title">Locations to scrape</div>
                <label className="city-check master">
                  <input type="checkbox" checked={all} onChange={toggleAll} />
                  <span>All cities</span>
                </label>
                {cities.all.map((c) => (
                  <label className="city-check" key={c}>
                    <input type="checkbox" checked={scrapeCities.has(c)} onChange={() => toggleCity(c)} />
                    <span>{cap(c)}</span>
                    {cities.isCustom(c) && (
                      <button
                        className="city-remove"
                        title="Remove city"
                        onClick={(e) => { e.preventDefault(); removeCity(c); }}
                      >✕</button>
                    )}
                  </label>
                ))}
                <div className="city-add">
                  <input
                    value={newCity}
                    onChange={(e) => setNewCity(e.target.value)}
                    onKeyDown={(e) => { if (e.key === "Enter") { e.preventDefault(); addCity(); } }}
                    placeholder="Add a city…"
                  />
                  <button onClick={addCity} disabled={!newCity.trim()}>Add</button>
                </div>
              </div>
            </>
          )}
        </div>

        <button className="btn btn-export" onClick={onExport}>
          <span className="glyph">↓</span> Export CSV
        </button>

        <button className="btn btn-primary" onClick={onScrape} disabled={scraping || n === 0}>
          {scraping && <span className="spinner" />}
          <span>{scraping ? "Scraping…" : "Scrape Now"}</span>
        </button>
      </div>
    </section>
  );
}
