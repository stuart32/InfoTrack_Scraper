import type { RunTrendPoint } from "../types";
import { fmtDateShort, fmtNum } from "../lib/format";

interface Props {
  trend: RunTrendPoint[];
}

// SVG drawn in a 0–100 viewBox; labels are HTML to avoid scaling distortion.
export function GrowthChart({ trend }: Props) {
  if (trend.length === 0) {
    return (
      <section className="card chart-card">
        <span className="eyebrow">Firm growth over time</span>
        <p className="growth-sub">No run history yet — run a scrape to start tracking growth.</p>
      </section>
    );
  }

  const n = trend.length;
  const maxCum = Math.max(1, ...trend.map((p) => p.cumulativeFirms));
  const maxNew = Math.max(1, ...trend.map((p) => p.newFirms));

  const cumTop = 6, cumBottom = 66, bandBottom = 100;
  const x = (i: number) => (n === 1 ? 50 : 4 + (i / (n - 1)) * 92);
  const yCum = (v: number) => cumBottom - (v / maxCum) * (cumBottom - cumTop);
  const yBarTop = (v: number) => bandBottom - (v / maxNew) * (bandBottom - 74);
  const barW = Math.min(3, (92 / n) * 0.55);

  const linePts = trend.map((p, i) => `${x(i).toFixed(2)},${yCum(p.cumulativeFirms).toFixed(2)}`).join(" ");
  const areaPath =
    `M ${x(0).toFixed(2)},${cumBottom} ` +
    trend.map((p, i) => `L ${x(i).toFixed(2)},${yCum(p.cumulativeFirms).toFixed(2)}`).join(" ") +
    ` L ${x(n - 1).toFixed(2)},${cumBottom} Z`;

  const latest = trend[n - 1];

  return (
    <section className="card chart-card growth-card">
      <span className="eyebrow">Firm growth over time</span>
      <div className="growth-sub">Cumulative unique firms &amp; new firms per run</div>

      <div className="growth-legend">
        <span><span className="swatch line" /> Cumulative firms · <strong>{fmtNum(latest.cumulativeFirms)}</strong></span>
        <span><span className="swatch bar" /> New per run</span>
      </div>

      <svg className="growth-svg" viewBox="0 0 100 100" preserveAspectRatio="none">
        <path d={areaPath} fill="#eef2fb" stroke="none" />
        {/* new-per-run bars (lower band) */}
        {trend.map((p, i) => (
          <rect
            key={p.runId}
            x={(x(i) - barW / 2).toFixed(2)}
            y={yBarTop(p.newFirms).toFixed(2)}
            width={barW.toFixed(2)}
            height={(bandBottom - yBarTop(p.newFirms)).toFixed(2)}
            fill="#9db4dd"
          />
        ))}
        {n > 1 && (
          <polyline
            points={linePts}
            fill="none"
            stroke="#3d5a9e"
            strokeWidth={1.5}
            vectorEffect="non-scaling-stroke"
            strokeLinejoin="round"
          />
        )}
      </svg>

      <div className="growth-xaxis">
        <span>{fmtDateShort(trend[0].date)}</span>
        <span>{fmtDateShort(latest.date)}</span>
      </div>
    </section>
  );
}
