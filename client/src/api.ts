import type { SolicitorQueryResult, ScrapeResponse, ScrapeRun, RunTrendPoint } from "./types";

// Override with VITE_API_BASE_URL; defaults to the local API.
const BASE = import.meta.env.VITE_API_BASE_URL ?? "http://localhost:5001/api";

export async function getSolicitors(
  locations?: string[],
  runId?: string
): Promise<SolicitorQueryResult | null> {
  const params = new URLSearchParams();
  if (locations?.length) params.set("locations", locations.join(","));
  if (runId) params.set("runId", runId);
  const qs = params.toString() ? `?${params}` : "";
  const res = await fetch(`${BASE}/solicitors${qs}`);
  if (!res.ok) throw new Error(`GET /solicitors failed: ${res.status}`);
  const data = await res.json();
  if ("message" in data) return null;
  return data as SolicitorQueryResult;
}

export async function runScrape(
  locations: string[]
): Promise<ScrapeResponse> {
  const params = locations.length ? `?locations=${locations.join(",")}` : "";
  const res = await fetch(`${BASE}/scrape${params}`, { method: "POST" });
  if (!res.ok) throw new Error(`POST /scrape failed: ${res.status}`);
  return (await res.json()) as ScrapeResponse;
}

export async function getRuns(): Promise<ScrapeRun[]> {
  const res = await fetch(`${BASE}/solicitors/runs`);
  if (!res.ok) throw new Error(`GET /solicitors/runs failed: ${res.status}`);
  return (await res.json()) as ScrapeRun[];
}

export async function getTrend(): Promise<RunTrendPoint[]> {
  const res = await fetch(`${BASE}/solicitors/trend`);
  if (!res.ok) throw new Error(`GET /solicitors/trend failed: ${res.status}`);
  return (await res.json()) as RunTrendPoint[];
}
