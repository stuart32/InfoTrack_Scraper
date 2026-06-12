import { useCallback, useEffect, useMemo, useState } from "react";
import { getSolicitors, getRuns, getTrend, runScrape } from "./api";
import { ScrapeControls } from "./components/ScrapeControls";
import { RunContext } from "./components/RunContext";
import { FilterBar } from "./components/FilterBar";
import { InsightCharts } from "./components/InsightCharts";
import { ProspectTable } from "./components/ProspectTable";
import { useProspects } from "./hooks/useProspects";
import { useHiddenFirms } from "./hooks/useHiddenFirms";
import { useCities } from "./hooks/useCities";
import { deriveReport } from "./lib/report";
import { exportBranchesToCsv } from "./export";
import { cap } from "./lib/format";
import type { Firm, ProspectReport, ScrapeRun, RunTrendPoint } from "./types";

function App() {
  const cities = useCities();
  const [scrapeCities, setScrapeCities] = useState<Set<string>>(() => new Set(cities.all));
  const [firms, setFirms] = useState<Firm[]>([]);
  const [report, setReport] = useState<ProspectReport | null>(null);
  const [run, setRun] = useState<ScrapeRun | null>(null);
  const [runs, setRuns] = useState<ScrapeRun[]>([]);
  const [trend, setTrend] = useState<RunTrendPoint[]>([]);
  const [activeTab, setActiveTab] = useState<"prospects" | "insights">("prospects");
  const [loading, setLoading] = useState(false);
  const [scraping, setScraping] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [notification, setNotification] = useState<string | null>(null);

  const hiddenFirms = useHiddenFirms();
  const view = useProspects(firms, hiddenFirms.hidden);

  function handleBulkAction() {
    const uids = [...view.selected];
    if (uids.length === 0) return;
    if (view.showHidden) hiddenFirms.unhide(uids);
    else hiddenFirms.hide(uids);
    view.clearSelection();
  }
  const filteredReport = useMemo(
    () => deriveReport(view.filtered, view.filterCities),
    [view.filtered, view.filterCities],
  );

  const loadRuns = useCallback(async () => {
    try { setRuns(await getRuns()); } catch { /* non-critical */ }
    try { setTrend(await getTrend()); } catch { /* non-critical */ }
  }, []);

  const loadData = useCallback(async (runId?: string) => {
    setLoading(true);
    setError(null);
    try {
      const result = await getSolicitors(undefined, runId);
      if (result) {
        setFirms(result.firms);
        setReport(result.report);
        setRun(result.run);
      } else {
        setFirms([]); setReport(null); setRun(null);
      }
    } catch (e) {
      setError(e instanceof Error ? e.message : "Failed to load data");
    } finally {
      setLoading(false);
    }
  }, []);

  useEffect(() => { loadRuns(); loadData(); }, [loadRuns, loadData]);

  async function handleScrape() {
    if (scrapeCities.size === 0) return;
    setScraping(true);
    setError(null);
    setNotification(null);
    try {
      const locations = [...scrapeCities]; // already lowercase city keys
      const result = await runScrape(locations);
      setFirms(result.firms);
      setReport(result.report);
      setRun(result.run);

      // Warn if any requested city returned nothing (likely a misspelt / unsupported city).
      const counts = new Map<string, number>();
      for (const s of result.run.segments) counts.set(s.location, (counts.get(s.location) ?? 0) + s.count);
      const empty = locations.filter((l) => (counts.get(l) ?? 0) === 0);
      if (empty.length) {
        setNotification(`No results for: ${empty.map(cap).join(", ")} — check the city name (the directories may not cover it).`);
      } else if (result.wasUnchanged) {
        setNotification("No changes detected — data is identical to the last run.");
      }
      await loadRuns();
    } catch (e) {
      setError(e instanceof Error ? e.message : "Scrape failed");
    } finally {
      setScraping(false);
    }
  }

  function handleExport() {
    if (!run) return;
    exportBranchesToCsv(view.filtered, view.filterCities, run.id.slice(0, 8));
  }

  const hasData = !!report && !!run && firms.length > 0;

  return (
    <div className="page">
      <header className="app-header">
        <h1>InfoTrack Solicitor Prospecting</h1>
        <p className="subtitle">Ranked conveyancing-solicitor leads, scraped and scored across multiple directories.</p>
      </header>

      <ScrapeControls
        cities={cities}
        scrapeCities={scrapeCities}
        setScrapeCities={setScrapeCities}
        scraping={scraping}
        onScrape={handleScrape}
        onExport={handleExport}
      />

      {error && <div className="banner error">{error}</div>}
      {notification && (
        <div className="banner notice">
          {notification}
          <button className="close" onClick={() => setNotification(null)}>×</button>
        </div>
      )}

      {loading && (
        <div className="loading-row"><span className="spinner-lg" /> Loading…</div>
      )}

      {!loading && hasData && (
        <>
          <RunContext
            runs={runs}
            currentRun={run!}
            report={report!}
            onSelectRun={(id) => loadData(id)}
          />

          <FilterBar firms={firms} view={view} />

          <div className="tabs">
            <button
              className={`tab ${activeTab === "prospects" ? "active" : ""}`}
              onClick={() => setActiveTab("prospects")}
            >
              Prospects <span className="tab-count">{view.showingCount}</span>
            </button>
            <button
              className={`tab ${activeTab === "insights" ? "active" : ""}`}
              onClick={() => setActiveTab("insights")}
            >
              Insights
            </button>
          </div>

          {activeTab === "prospects"
            ? <ProspectTable view={view} onBulkAction={handleBulkAction} />
            : <InsightCharts report={filteredReport} trend={trend} />}

        </>
      )}

      {!loading && !hasData && (
        <div className="empty-state">No data yet. Choose locations and press “Scrape Now”.</div>
      )}
    </div>
  );
}

export default App;
