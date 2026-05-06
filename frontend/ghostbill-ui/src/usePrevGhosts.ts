import { useMemo, useState } from "react";

const STORAGE_KEY = "ghostbill_prev_ghosts";

function readPrevGhosts() {
  if (typeof window === "undefined") {
    return new Set<string>();
  }

  try {
    const rawValue = window.localStorage.getItem(STORAGE_KEY);
    if (!rawValue) {
      return new Set<string>();
    }

    const parsed = JSON.parse(rawValue);
    if (!Array.isArray(parsed)) {
      return new Set<string>();
    }

    return new Set(parsed.filter((value): value is string => typeof value === "string"));
  } catch {
    return new Set<string>();
  }
}

function persistPrevGhosts(names: string[]) {
  if (typeof window === "undefined") {
    return;
  }

  window.localStorage.setItem(STORAGE_KEY, JSON.stringify([...names].sort((left, right) => left.localeCompare(right))));
}

export function usePrevGhosts() {
  const [prevGhostNames] = useState<Set<string>>(() => readPrevGhosts());

  return useMemo(
    () => ({
      prevGhostNames,
      saveGhostNames(names: string[]) {
        persistPrevGhosts(names);
      },
    }),
    [prevGhostNames],
  );
}
