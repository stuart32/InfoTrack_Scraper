import { useEffect, useState } from "react";
import { ALL_CITIES, normaliseCity } from "../lib/format";

// User-editable scrape-location list: the 8 defaults plus any custom cities the user adds.
// Only the custom additions are persisted (defaults are always present and can't be lost).
const KEY = "infotrack:customCities";

function loadCustom(): string[] {
  try {
    const raw = localStorage.getItem(KEY);
    return raw ? (JSON.parse(raw) as string[]) : [];
  } catch {
    return [];
  }
}

export function useCities() {
  const [custom, setCustom] = useState<string[]>(loadCustom);

  useEffect(() => {
    try { localStorage.setItem(KEY, JSON.stringify(custom)); } catch { /* storage unavailable */ }
  }, [custom]);

  const all = [...ALL_CITIES, ...custom];

  function add(raw: string): string | null {
    const c = normaliseCity(raw);
    if (!c || all.includes(c)) return null;
    setCustom((prev) => [...prev, c]);
    return c;
  }
  function remove(city: string) {
    setCustom((prev) => prev.filter((c) => c !== city));
  }

  return { all, isCustom: (c: string) => custom.includes(c), add, remove };
}
