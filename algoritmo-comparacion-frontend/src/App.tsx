import { useMemo, useState } from "react";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { useForm } from "react-hook-form";
import { analyzeMerge, compare, getHistoryEntry, listHistory, resolveMerge, resolveMergeRecommended } from "./api";
import type {
  DiagramComparisonResult,
  DiagramMergeAnalysisResult,
  DiagramMergeResolutionResult,
  ViewMode,
} from "./types";

const compareSeed = `{
  "left": {
    "diagramId": "v1",
    "nodes": [
      { "id": "api", "type": "service", "label": "API" }
    ],
    "edges": []
  },
  "right": {
    "diagramId": "v2",
    "nodes": [
      { "id": "api", "type": "service", "label": "API Gateway" }
    ],
    "edges": []
  }
}`;

const mergeSeed = `{
  "base": {
    "diagramId": "base",
    "nodes": [
      {
        "id": "api",
        "type": "service",
        "label": "API",
        "properties": { "protocol": "http" }
      }
    ],
    "edges": []
  },
  "left": {
    "diagramId": "left",
    "nodes": [
      {
        "id": "api",
        "type": "service",
        "label": "API Gateway",
        "properties": { "protocol": "grpc" }
      }
    ],
    "edges": []
  },
  "right": {
    "diagramId": "right",
    "nodes": [
      {
        "id": "api",
        "type": "service",
        "label": "Public API",
        "properties": { "protocol": "https" }
      }
    ],
    "edges": []
  },
  "nodeChoices": [
    {
      "elementKey": "node:id:api",
      "propertyName": "label",
      "strategy": "KeepLeft"
    },
    {
      "elementKey": "node:id:api",
      "propertyName": "properties.protocol",
      "strategy": "KeepRight"
    }
  ],
  "edgeChoices": []
}`;

type JsonFormValues = {
  payload: string;
};

type HistoryFilterValues = {
  operationType: string;
};

function App() {
  const queryClient = useQueryClient();
  const [view, setView] = useState<ViewMode>("compare");
  const [status, setStatus] = useState("Ready");
  const [error, setError] = useState<string | null>(null);
  const [compareResult, setCompareResult] = useState<DiagramComparisonResult | null>(null);
  const [mergeAnalysisResult, setMergeAnalysisResult] = useState<DiagramMergeAnalysisResult | null>(null);
  const [mergeResolutionResult, setMergeResolutionResult] = useState<DiagramMergeResolutionResult | null>(null);
  const [selectedHistoryId, setSelectedHistoryId] = useState<string | null>(null);
  const [appliedHistoryFilter, setAppliedHistoryFilter] = useState("");

  const compareForm = useForm<JsonFormValues>({
    defaultValues: {
      payload: compareSeed,
    },
  });

  const mergeForm = useForm<JsonFormValues>({
    defaultValues: {
      payload: mergeSeed,
    },
  });

  const historyFilterForm = useForm<HistoryFilterValues>({
    defaultValues: {
      operationType: "",
    },
  });

  const historyQuery = useQuery({
    queryKey: ["history", appliedHistoryFilter],
    queryFn: () => listHistory(appliedHistoryFilter || undefined),
  });

  const selectedHistoryQuery = useQuery({
    queryKey: ["history-detail", selectedHistoryId],
    queryFn: () => getHistoryEntry(selectedHistoryId!),
    enabled: Boolean(selectedHistoryId),
  });

  const compareMutation = useMutation({
    mutationFn: compare,
    onMutate: () => {
      setStatus("Running semantic comparison...");
      setError(null);
    },
    onSuccess: async (result) => {
      setCompareResult(result);
      setMergeAnalysisResult(null);
      setMergeResolutionResult(null);
      setView("compare");
      setStatus("Comparison completed");
      await queryClient.invalidateQueries({ queryKey: ["history"] });
    },
    onError: handleMutationError,
  });

  const mergeAnalyzeMutation = useMutation({
    mutationFn: analyzeMerge,
    onMutate: () => {
      setStatus("Analyzing merge conflict graph...");
      setError(null);
    },
    onSuccess: async (result) => {
      setMergeAnalysisResult(result);
      setMergeResolutionResult(null);
      setView("merge");
      setStatus("Merge analysis completed");
      await queryClient.invalidateQueries({ queryKey: ["history"] });
    },
    onError: handleMutationError,
  });

  const mergeResolveMutation = useMutation({
    mutationFn: resolveMerge,
    onMutate: () => {
      setStatus("Applying chosen merge strategies...");
      setError(null);
    },
    onSuccess: async (result) => {
      setMergeResolutionResult(result);
      setMergeAnalysisResult(null);
      setView("merge");
      setStatus("Manual merge resolution completed");
      await queryClient.invalidateQueries({ queryKey: ["history"] });
    },
    onError: handleMutationError,
  });

  const mergeRecommendedMutation = useMutation({
    mutationFn: resolveMergeRecommended,
    onMutate: () => {
      setStatus("Applying recommended resolution plan...");
      setError(null);
    },
    onSuccess: async (result) => {
      setMergeResolutionResult(result);
      setMergeAnalysisResult(null);
      setView("merge");
      setStatus("Recommended merge resolution completed");
      await queryClient.invalidateQueries({ queryKey: ["history"] });
    },
    onError: handleMutationError,
  });

  const busy =
    compareMutation.isPending ||
    mergeAnalyzeMutation.isPending ||
    mergeResolveMutation.isPending ||
    mergeRecommendedMutation.isPending ||
    historyQuery.isFetching;

  const heroSummary = useMemo(() => {
    if (compareResult) {
      return `Similarity ${(compareResult.similarityScore * 100).toFixed(0)}% with ${compareResult.modifiedNodes.length} modified nodes.`;
    }

    if (mergeResolutionResult) {
      return mergeResolutionResult.isFullyResolved
        ? `Merge resolved with ${mergeResolutionResult.appliedNodeResolutions.length + mergeResolutionResult.appliedEdgeResolutions.length} decisions.`
        : `Merge still has ${mergeResolutionResult.remainingNodeConflicts.length + mergeResolutionResult.remainingEdgeConflicts.length} pending conflicts.`;
    }

    if (mergeAnalysisResult) {
      return mergeAnalysisResult.hasConflicts
        ? `Merge analysis found ${mergeAnalysisResult.nodeConflicts.length + mergeAnalysisResult.edgeConflicts.length} conflicts.`
        : "Merge analysis can be applied without conflicts.";
    }

    return "Open a payload, inspect changes, and keep the timeline under control.";
  }, [compareResult, mergeAnalysisResult, mergeResolutionResult]);

  function handleMutationError(reason: unknown) {
    setError(reason instanceof Error ? reason.message : "Unexpected error");
    setStatus("Failed");
  }

  function submitCompare(values: JsonFormValues) {
    compareMutation.mutate(parseJson(values.payload));
  }

  function submitMergeAnalyze(values: JsonFormValues) {
    mergeAnalyzeMutation.mutate(parseJson(values.payload));
  }

  function submitMergeResolve(values: JsonFormValues) {
    mergeResolveMutation.mutate(parseJson(values.payload));
  }

  function submitMergeRecommended(values: JsonFormValues) {
    mergeRecommendedMutation.mutate(parseJson(values.payload));
  }

  function applyHistoryFilter(values: HistoryFilterValues) {
    setAppliedHistoryFilter(values.operationType.trim());
    setSelectedHistoryId(null);
    void queryClient.invalidateQueries({ queryKey: ["history"] });
  }

  function parseJson(value: string): unknown {
    return JSON.parse(value) as unknown;
  }

  const historyItems = historyQuery.data ?? [];
  const selectedHistoryEntry = selectedHistoryQuery.data ?? null;

  return (
    <div className="min-h-screen bg-transparent text-slate-100">
      <div className="grid min-h-screen grid-cols-1 xl:grid-cols-[320px_minmax(0,1fr)]">
        <aside className="border-b border-white/10 bg-slate-950/70 p-4 backdrop-blur xl:border-r xl:border-b-0">
          <div className="space-y-4">
            <section className="rounded-[28px] border border-white/10 bg-slate-950/60 p-5 shadow-2xl shadow-black/20">
              <p className="mb-2 text-xs font-semibold uppercase tracking-[0.24em] text-orange-300">Diagram Version Desk</p>
              <h1 className="text-3xl font-semibold leading-none text-slate-50">Versionado semantico para diagramas</h1>
              <p className="mt-4 text-sm text-slate-400">{heroSummary}</p>
            </section>

            <nav className="grid gap-2 rounded-[28px] border border-white/10 bg-slate-950/60 p-3 shadow-2xl shadow-black/20">
              <NavButton active={view === "compare"} onClick={() => setView("compare")}>
                Compare
              </NavButton>
              <NavButton active={view === "merge"} onClick={() => setView("merge")}>
                Merge
              </NavButton>
              <NavButton active={view === "history"} onClick={() => setView("history")}>
                History
              </NavButton>
            </nav>

            <section className="flex items-start gap-3 rounded-[28px] border border-white/10 bg-slate-950/60 p-4 shadow-2xl shadow-black/20">
              <span className={`mt-1 h-3 w-3 rounded-full ${busy ? "bg-emerald-300 shadow-[0_0_0_8px_rgba(110,231,183,0.12)]" : "bg-white/20"}`} />
              <div>
                <strong className="text-sm text-slate-50">{status}</strong>
                <p className="mt-1 text-sm text-slate-400">{error ?? "Backend connected to compare, merge, and inspect operation history."}</p>
              </div>
            </section>

            <section className="flex min-h-[320px] flex-col gap-3 rounded-[28px] border border-white/10 bg-slate-950/60 p-4 shadow-2xl shadow-black/20">
              <div className="flex items-center justify-between gap-3">
                <h2 className="text-sm font-semibold uppercase tracking-[0.16em] text-slate-300">Timeline</h2>
                <button
                  className="rounded-full border border-white/10 px-4 py-2 text-sm text-slate-200 transition hover:border-orange-300/50 hover:text-white"
                  onClick={() => void historyQuery.refetch()}
                  disabled={busy}
                >
                  Refresh
                </button>
              </div>

              <form className="space-y-2" onSubmit={historyFilterForm.handleSubmit(applyHistoryFilter)}>
                <input
                  {...historyFilterForm.register("operationType")}
                  className="w-full rounded-2xl border border-white/10 bg-slate-950/80 px-4 py-3 text-sm text-slate-100 outline-none ring-0 placeholder:text-slate-500 focus:border-orange-300/40"
                  placeholder="Filter by operation type"
                />
                <button className="w-full rounded-full bg-white/5 px-4 py-2 text-sm text-slate-200 transition hover:border-orange-300/50 hover:bg-white/10" type="submit">
                  Apply Filter
                </button>
              </form>

              <div className="grid gap-3 overflow-auto pr-1">
                {historyItems.map((item) => (
                  <button
                    key={item.id}
                    className={`rounded-3xl border px-4 py-4 text-left transition ${
                      selectedHistoryId === item.id
                        ? "border-orange-300/40 bg-orange-400/10"
                        : "border-white/8 bg-white/[0.03] hover:border-orange-300/30 hover:bg-white/[0.06]"
                    }`}
                    onClick={() => {
                      setSelectedHistoryId(item.id);
                      setView("history");
                    }}
                  >
                    <span className="mb-2 inline-flex rounded-full bg-white/8 px-2.5 py-1 text-[11px] uppercase tracking-[0.16em] text-orange-100">
                      {item.operationType}
                    </span>
                    <strong className="block text-sm text-slate-50">{new Date(item.createdAtUtc).toLocaleString()}</strong>
                    <p className="mt-2 text-sm text-slate-400">{item.summary}</p>
                  </button>
                ))}

                {historyItems.length === 0 && (
                  <EmptyState title="No timeline entries yet" body="Run a compare or merge action to populate the operation history." />
                )}
              </div>
            </section>
          </div>
        </aside>

        <main className="p-4">
          {view === "compare" && (
            <div className="grid min-h-[calc(100vh-2rem)] grid-cols-1 gap-4 2xl:grid-cols-[minmax(0,1.05fr)_minmax(360px,0.95fr)]">
              <section className="flex min-w-0 flex-col gap-4 rounded-[28px] border border-white/10 bg-slate-950/80 p-4 shadow-2xl shadow-black/20">
                <div className="flex flex-wrap items-center justify-between gap-3">
                  <h2 className="text-lg font-semibold text-slate-50">Comparison Payload</h2>
                  <div className="flex flex-wrap gap-2">
                    <button
                      className="rounded-full border border-white/10 px-4 py-2 text-sm text-slate-200 transition hover:border-orange-300/50"
                      onClick={() => compareForm.reset({ payload: compareSeed })}
                      type="button"
                    >
                      Reset
                    </button>
                    <button
                      className="rounded-full bg-linear-to-r from-orange-400 to-amber-300 px-4 py-2 text-sm font-semibold text-slate-950 transition hover:brightness-110"
                      onClick={compareForm.handleSubmit(submitCompare)}
                      type="button"
                      disabled={busy}
                    >
                      Run Compare
                    </button>
                  </div>
                </div>

                <textarea
                  {...compareForm.register("payload")}
                  className="min-h-[540px] w-full flex-1 resize-y rounded-[24px] border border-white/10 bg-slate-950/90 p-5 font-mono text-sm leading-6 text-slate-100 outline-none placeholder:text-slate-500 focus:border-orange-300/40"
                  spellCheck={false}
                />
              </section>

              <section className="flex min-w-0 flex-col gap-4 rounded-[28px] border border-white/10 bg-slate-950/80 p-4 shadow-2xl shadow-black/20">
                <div className="flex items-center justify-between gap-3">
                  <h2 className="text-lg font-semibold text-slate-50">Inspection</h2>
                </div>

                {compareResult ? (
                  <>
                    <div className="grid grid-cols-2 gap-3 lg:grid-cols-4">
                      <Metric label="Similarity" value={`${(compareResult.similarityScore * 100).toFixed(0)}%`} />
                      <Metric label="Modified Nodes" value={String(compareResult.modifiedNodes.length)} />
                      <Metric label="Added Nodes" value={String(compareResult.addedNodes.length)} />
                      <Metric label="Removed Nodes" value={String(compareResult.removedNodes.length)} />
                    </div>

                    <pre className="min-h-[420px] flex-1 overflow-auto rounded-[24px] border border-white/6 bg-slate-950/90 p-4 text-sm text-slate-200">
                      {JSON.stringify(compareResult, null, 2)}
                    </pre>
                  </>
                ) : (
                  <EmptyState
                    title="No comparison executed yet"
                    body="Run a compare request to inspect semantic matches, differences, and the similarity score."
                  />
                )}
              </section>
            </div>
          )}

          {view === "merge" && (
            <div className="grid min-h-[calc(100vh-2rem)] grid-cols-1 gap-4 2xl:grid-cols-[minmax(0,1.05fr)_minmax(360px,0.95fr)]">
              <section className="flex min-w-0 flex-col gap-4 rounded-[28px] border border-white/10 bg-slate-950/80 p-4 shadow-2xl shadow-black/20">
                <div className="flex flex-wrap items-center justify-between gap-3">
                  <h2 className="text-lg font-semibold text-slate-50">Merge Payload</h2>
                  <div className="flex flex-wrap gap-2">
                    <button
                      className="rounded-full border border-white/10 px-4 py-2 text-sm text-slate-200 transition hover:border-orange-300/50"
                      onClick={() => mergeForm.reset({ payload: mergeSeed })}
                      type="button"
                    >
                      Reset
                    </button>
                    <button
                      className="rounded-full border border-white/10 px-4 py-2 text-sm text-slate-200 transition hover:border-orange-300/50"
                      onClick={mergeForm.handleSubmit(submitMergeAnalyze)}
                      type="button"
                      disabled={busy}
                    >
                      Analyze
                    </button>
                    <button
                      className="rounded-full border border-white/10 px-4 py-2 text-sm text-slate-200 transition hover:border-orange-300/50"
                      onClick={mergeForm.handleSubmit(submitMergeRecommended)}
                      type="button"
                      disabled={busy}
                    >
                      Resolve Recommended
                    </button>
                    <button
                      className="rounded-full bg-linear-to-r from-orange-400 to-amber-300 px-4 py-2 text-sm font-semibold text-slate-950 transition hover:brightness-110"
                      onClick={mergeForm.handleSubmit(submitMergeResolve)}
                      type="button"
                      disabled={busy}
                    >
                      Resolve Manual
                    </button>
                  </div>
                </div>

                <textarea
                  {...mergeForm.register("payload")}
                  className="min-h-[540px] w-full flex-1 resize-y rounded-[24px] border border-white/10 bg-slate-950/90 p-5 font-mono text-sm leading-6 text-slate-100 outline-none placeholder:text-slate-500 focus:border-orange-300/40"
                  spellCheck={false}
                />
              </section>

              <section className="flex min-w-0 flex-col gap-4 rounded-[28px] border border-white/10 bg-slate-950/80 p-4 shadow-2xl shadow-black/20">
                <div className="flex items-center justify-between gap-3">
                  <h2 className="text-lg font-semibold text-slate-50">Merge Console</h2>
                </div>

                {mergeResolutionResult ? (
                  <>
                    <div className="grid grid-cols-2 gap-3 lg:grid-cols-3">
                      <Metric label="Resolved" value={mergeResolutionResult.isFullyResolved ? "Yes" : "Partial"} />
                      <Metric
                        label="Applied"
                        value={String(mergeResolutionResult.appliedNodeResolutions.length + mergeResolutionResult.appliedEdgeResolutions.length)}
                      />
                      <Metric
                        label="Pending"
                        value={String(mergeResolutionResult.remainingNodeConflicts.length + mergeResolutionResult.remainingEdgeConflicts.length)}
                      />
                    </div>

                    <pre className="min-h-[420px] flex-1 overflow-auto rounded-[24px] border border-white/6 bg-slate-950/90 p-4 text-sm text-slate-200">
                      {JSON.stringify(mergeResolutionResult, null, 2)}
                    </pre>
                  </>
                ) : mergeAnalysisResult ? (
                  <>
                    <div className="grid grid-cols-2 gap-3 lg:grid-cols-3">
                      <Metric label="Conflicts" value={String(mergeAnalysisResult.nodeConflicts.length + mergeAnalysisResult.edgeConflicts.length)} />
                      <Metric label="Node Conflicts" value={String(mergeAnalysisResult.nodeConflicts.length)} />
                      <Metric label="Edge Conflicts" value={String(mergeAnalysisResult.edgeConflicts.length)} />
                    </div>

                    <pre className="min-h-[420px] flex-1 overflow-auto rounded-[24px] border border-white/6 bg-slate-950/90 p-4 text-sm text-slate-200">
                      {JSON.stringify(mergeAnalysisResult, null, 2)}
                    </pre>
                  </>
                ) : (
                  <EmptyState
                    title="No merge action executed yet"
                    body="Analyze or resolve a merge payload to inspect conflicts and applied decisions."
                  />
                )}
              </section>
            </div>
          )}

          {view === "history" && (
            <div className="grid min-h-[calc(100vh-2rem)] grid-cols-1 gap-4">
              <section className="flex min-w-0 flex-col gap-4 rounded-[28px] border border-white/10 bg-slate-950/80 p-4 shadow-2xl shadow-black/20">
                <div className="flex items-center justify-between gap-3">
                  <h2 className="text-lg font-semibold text-slate-50">History Detail</h2>
                  <button
                    className="rounded-full border border-white/10 px-4 py-2 text-sm text-slate-200 transition hover:border-orange-300/50"
                    onClick={() => void historyQuery.refetch()}
                    disabled={busy}
                  >
                    Refresh Timeline
                  </button>
                </div>

                {selectedHistoryEntry ? (
                  <div className="grid gap-4">
                    <div className="rounded-[24px] border border-white/10 bg-white/[0.03] p-4">
                      <span className="mb-2 inline-flex rounded-full bg-white/8 px-2.5 py-1 text-[11px] uppercase tracking-[0.16em] text-orange-100">
                        {selectedHistoryEntry.operationType}
                      </span>
                      <strong className="block text-slate-50">{new Date(selectedHistoryEntry.createdAtUtc).toLocaleString()}</strong>
                      <p className="mt-2 text-sm text-slate-400">{selectedHistoryEntry.summary}</p>
                    </div>

                    <div className="grid gap-4 xl:grid-cols-2">
                      <section className="min-w-0 rounded-[24px] border border-white/10 bg-slate-950/90 p-4">
                        <h3 className="mb-3 text-sm font-semibold uppercase tracking-[0.16em] text-slate-300">Request</h3>
                        <pre className="overflow-auto text-sm text-slate-200">{selectedHistoryEntry.requestJson}</pre>
                      </section>
                      <section className="min-w-0 rounded-[24px] border border-white/10 bg-slate-950/90 p-4">
                        <h3 className="mb-3 text-sm font-semibold uppercase tracking-[0.16em] text-slate-300">Response</h3>
                        <pre className="overflow-auto text-sm text-slate-200">{selectedHistoryEntry.responseJson}</pre>
                      </section>
                    </div>
                  </div>
                ) : (
                  <EmptyState
                    title="No history item selected"
                    body="Choose an operation from the timeline to inspect the stored request and response."
                  />
                )}
              </section>
            </div>
          )}
        </main>
      </div>
    </div>
  );
}

function NavButton({
  active,
  onClick,
  children,
}: {
  active: boolean;
  onClick: () => void;
  children: string;
}) {
  return (
    <button
      className={`w-full rounded-full px-4 py-3 text-left text-sm font-medium transition ${
        active
          ? "bg-linear-to-r from-orange-400 to-amber-300 text-slate-950"
          : "border border-white/10 bg-white/[0.03] text-slate-200 hover:border-orange-300/40 hover:text-white"
      }`}
      onClick={onClick}
    >
      {children}
    </button>
  );
}

function Metric({ label, value }: { label: string; value: string }) {
  return (
    <div className="rounded-[22px] border border-white/8 bg-white/[0.03] px-4 py-3">
      <span className="block text-xs uppercase tracking-[0.14em] text-slate-400">{label}</span>
      <strong className="text-xl text-slate-50">{value}</strong>
    </div>
  );
}

function EmptyState({ title, body }: { title: string; body: string }) {
  return (
    <div className="rounded-[24px] border border-dashed border-white/12 bg-white/[0.02] p-6">
      <h3 className="text-lg font-semibold text-slate-50">{title}</h3>
      <p className="mt-2 max-w-2xl text-sm text-slate-400">{body}</p>
    </div>
  );
}

export default App;
