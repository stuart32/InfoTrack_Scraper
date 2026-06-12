import type { ProspectReport, ScrapeRun } from "../types";
import { fmtDateTime, fmtDateTimeShort, fmtNum } from "../lib/format";

interface Props {
  runs: ScrapeRun[]; // oldest -> newest (as stored)
  currentRun: ScrapeRun;
  report: ProspectReport;
  onSelectRun: (runId: string) => void;
}

export function RunContext({ runs, currentRun, report, onSelectRun }: Props) {
  const newestFirst = [...runs].reverse();
  const latestId = runs[runs.length - 1]?.id;

  const meta = `${fmtNum(report.totalFirms)} firms · ${currentRun.sources.join(" + ")} · ${fmtDateTime(currentRun.completedAt)}`;

  return (
    <section className="run-context">
      <label className="run-select-label">
        <span>Run</span>
        <select className="app-select" value={currentRun.id} onChange={(e) => onSelectRun(e.target.value)}>
          {newestFirst.map((r) => (
            <option key={r.id} value={r.id}>
              {r.id === latestId ? "Latest run · " : ""}{fmtDateTimeShort(r.completedAt)}
            </option>
          ))}
        </select>
      </label>

      <div className="divider" />
      <div className="run-meta">{meta}</div>

      <div className="spacer" />

      <span className="pill-new">
        <span className="dot" />
        {report.newThisRun} new
      </span>
    </section>
  );
}
