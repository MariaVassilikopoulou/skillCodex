import { useMemo, useState } from "react";

const STORAGE_KEY = "ghostbill_dismissed";

function readDismissed() {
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

function persistDismissed(values: Set<string>) {
  if (typeof window === "undefined") {
    return;
  }

  window.localStorage.setItem(STORAGE_KEY, JSON.stringify(Array.from(values).sort()));
}

export function useDismissed() {
  const [dismissedNames, setDismissedNames] = useState<Set<string>>(() => readDismissed());

  const api = useMemo(
    () => ({
      dismissedNames,
      dismissMerchant(merchant: string) {
        setDismissedNames((current) => {
          const next = new Set(current);
          next.add(merchant);
          persistDismissed(next);
          return next;
        });
      },
      restoreMerchant(merchant: string) {
        setDismissedNames((current) => {
          const next = new Set(current);
          next.delete(merchant);
          persistDismissed(next);
          return next;
        });
      },
    }),
    [dismissedNames],
  );

  return api;
}
