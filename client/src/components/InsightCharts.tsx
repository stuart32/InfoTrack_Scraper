import type { ProspectReport, RunTrendPoint } from "../types";
import { cap, fmtNum, RATING_COLORS, sourceLabel } from "../lib/format";
import { GrowthChart } from "./GrowthChart";

interface Props {
  report: ProspectReport;
  trend: RunTrendPoint[];
}

const TOP_N = 6;
const REVIEW_BLUE = "#9db4dd";

type Bar = { label: string; value: number; display?: string; barColor?: string; labelColor?: string };

// One ranked/bucketed bar list — shared by every leaderboard, distribution and coverage card.
// Bars use a 2% minimum width so tiny non-zero values stay visible; labels truncate (see CSS).
function Bars({ rows }: { rows: Bar[] }) {
  const max = Math.max(1, ...rows.map((r) => r.value));
  return (
    <>
      {rows.map((r, i) => {
        const pct = Math.max(2, Math.round((r.value / max) * 100));
        const fill = r.barColor ? { width: `${pct}%`, background: r.barColor } : { width: `${pct}%` };
        return (
          <div className="bar-row" key={`${r.label}-${i}`}>
            <div className="bar-head">
              <span className="bar-label" style={r.labelColor ? { color: r.labelColor } : undefined}>{r.label}</span>
              <span className="bar-value">{r.display ?? fmtNum(r.value)}</span>
            </div>
            <div className="bar-track">
              <div className="bar-fill" style={fill} />
            </div>
          </div>
        );
      })}
    </>
  );
}

export function InsightCharts({ report, trend }: Props) {
  // Leaderboards — capped to a fixed top N so same-row cards stay equal height.
  const topProspects: Bar[] = report.topByLeadScore.slice(0, TOP_N)
    .map((f) => ({ label: f.name, value: f.value, display: f.value.toFixed(1) }));
  const mostReviewed: Bar[] = report.topByReviews.slice(0, TOP_N)
    .map((f) => ({ label: f.name, value: f.value, barColor: REVIEW_BLUE }));
  // Cities are a small bounded set — show them all in a scroll area rather than capping.
  const cities: Bar[] = report.cityDensity.map((c) => ({ label: cap(c.city), value: c.firmCount }));

  // Distributions — fixed buckets.
  const rating: Bar[] = report.ratingDistribution.map((r) => ({
    label: r.label, value: r.count,
    barColor: RATING_COLORS[r.label] ?? "#5b6573", labelColor: RATING_COLORS[r.label] ?? "#5b6573",
  }));
  const leadDist: Bar[] = report.leadScoreDistribution.map((b) => ({ label: b.label, value: b.count }));
  const reviewsDist: Bar[] = report.reviewsDistribution.map((b) => ({ label: b.label, value: b.count, barColor: REVIEW_BLUE }));

  // Coverage depth.
  const coverage: Bar[] = report.sourceCoverage.map((b) => ({
    label: b.label === "2 sources" ? "2 sources (on both)" : b.label, value: b.count,
  }));

  return (
    <div className="insights-bands">
      {/* Band 1 — Leaderboards (ranked top-N lists) */}
      <section className="chart-band cols-3">
        <div className="card chart-card insight-card">
          <span className="eyebrow">Top prospects (lead score)</span>
          <Bars rows={topProspects} />
        </div>
        <div className="card chart-card insight-card">
          <span className="eyebrow">Most reviewed</span>
          <Bars rows={mostReviewed} />
        </div>
        <div className="card chart-card insight-card">
          <span className="eyebrow">Market density by city</span>
          <div className="bar-scroll"><Bars rows={cities} /></div>
        </div>
      </section>

      {/* Band 2 — Distributions (fixed buckets) */}
      <section className="chart-band cols-3">
        <div className="card chart-card insight-card">
          <span className="eyebrow">Rating distribution</span>
          <Bars rows={rating} />
        </div>
        <div className="card chart-card insight-card">
          <span className="eyebrow">Lead-score distribution</span>
          <Bars rows={leadDist} />
        </div>
        <div className="card chart-card insight-card">
          <span className="eyebrow">Reviews distribution</span>
          <Bars rows={reviewsDist} />
        </div>
      </section>

      {/* Band 3 — Coverage + growth (1fr 2fr, never leaves the time series alone) */}
      <section className="chart-band cols-1-2">
        <div className="card chart-card insight-card">
          <span className="eyebrow">Source coverage</span>
          <Bars rows={coverage} />
          <div className="coverage-footer">
            <span className="eyebrow">Reach per directory</span>
            {report.sourceBreakdown.map((s) => (
              <span key={s.source}>{sourceLabel(s.source)} · <strong>{fmtNum(s.firmCount)}</strong></span>
            ))}
          </div>
        </div>
        <GrowthChart trend={trend} />
      </section>
    </div>
  );
}
