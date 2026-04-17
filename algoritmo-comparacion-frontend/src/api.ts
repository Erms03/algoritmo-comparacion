import type {
  DiagramComparisonResult,
  DiagramMergeAnalysisResult,
  DiagramMergeResolutionResult,
  OperationHistoryEntry,
  OperationHistorySummary,
} from "./types";

const API_BASE_URL = import.meta.env.VITE_API_BASE_URL ?? "https://localhost:7158";

async function request<T>(path: string, init?: RequestInit): Promise<T> {
  const response = await fetch(`${API_BASE_URL}${path}`, {
    ...init,
    headers: {
      "Content-Type": "application/json",
      ...(init?.headers ?? {}),
    },
  });

  if (!response.ok) {
    const text = await response.text();
    throw new Error(text || `Request failed with status ${response.status}`);
  }

  return response.json() as Promise<T>;
}

export function compare(payload: unknown) {
  return request<DiagramComparisonResult>("/api/compare", {
    method: "POST",
    body: JSON.stringify(payload),
  });
}

export function analyzeMerge(payload: unknown) {
  return request<DiagramMergeAnalysisResult>("/api/merge/analyze", {
    method: "POST",
    body: JSON.stringify(payload),
  });
}

export function resolveMerge(payload: unknown) {
  return request<DiagramMergeResolutionResult>("/api/merge/resolve", {
    method: "POST",
    body: JSON.stringify(payload),
  });
}

export function resolveMergeRecommended(payload: unknown) {
  return request<DiagramMergeResolutionResult>("/api/merge/resolve/recommended", {
    method: "POST",
    body: JSON.stringify(payload),
  });
}

export function listHistory(operationType?: string) {
  const query = operationType ? `?limit=20&operationType=${encodeURIComponent(operationType)}` : "?limit=20";
  return request<OperationHistorySummary[]>(`/api/history${query}`);
}

export function getHistoryEntry(id: string) {
  return request<OperationHistoryEntry>(`/api/history/${id}`);
}
