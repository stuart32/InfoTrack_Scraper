import { useEffect, useState } from "react";

// Client-side "don't care" list (e.g. existing customers). Persisted in localStorage so it
// survives reloads and scrapes — keyed by firmUid (stable across runs). No server involvement.
const KEY = "infotrack:hiddenFirms";

function load(): Set<string> {
  try {
    const raw = localStorage.getItem(KEY);
    return new Set(raw ? (JSON.parse(raw) as string[]) : []);
  } catch {
    return new Set();
  }
}

export function useHiddenFirms() {
  const [hidden, setHidden] = useState<Set<string>>(load);

  useEffect(() => {
    try {
      localStorage.setItem(KEY, JSON.stringify([...hidden]));
    } catch {
      /* storage unavailable — hiding still works for the session */
    }
  }, [hidden]);

  function hide(uids: string[]) {
    setHidden((prev) => new Set([...prev, ...uids]));
  }
  function unhide(uids: string[]) {
    setHidden((prev) => {
      const next = new Set(prev);
      uids.forEach((u) => next.delete(u));
      return next;
    });
  }

  return { hidden, hide, unhide };
}
