import { useMemo, useState } from "react";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { useForm } from "react-hook-form";
import { analyzeMerge, compare, getHistoryEntry, listHistory, resolveMerge, resolveMergeRecommended } from "./api";
import type {
  ConflictResolutionOption,
  DiagramComparisonResult,
  DiagramEdge,
  DiagramMergeAnalysisResult,
  DiagramMergeResolutionResult,
  DiagramNode,
  EdgeMergeConflict,
  NodeMergeConflict,
  PropertyChange,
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

type ConflictSelection =
  | { kind: "node"; index: number }
  | { kind: "edge"; index: number }
  | null;

type CompareSelection =
  | { kind: "node"; index: number }
  | { kind: "edge"; index: number }
  | null;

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
  const [selectedConflict, setSelectedConflict] = useState<ConflictSelection>(null);
  const [selectedCompareChange, setSelectedCompareChange] = useState<CompareSelection>(null);

  const compareForm = useForm<JsonFormValues>({
    defaultValues: { payload: compareSeed },
  });

  const mergeForm = useForm<JsonFormValues>({
    defaultValues: { payload: mergeSeed },
  });

  const historyFilterForm = useForm<HistoryFilterValues>({
    defaultValues: { operationType: "" },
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
      setSelectedCompareChange(initialCompareSelection(result));
      setMergeAnalysisResult(null);
      setMergeResolutionResult(null);
      setSelectedConflict(null);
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
      setSelectedConflict(initialConflictSelection(result));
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
      setSelectedConflict(initialConflictSelection(result));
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
      setSelectedConflict(initialConflictSelection(result));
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

  const historyItems = historyQuery.data ?? [];
  const selectedHistoryEntry = selectedHistoryQuery.data ?? null;

  const compareChanges = useMemo(() => collectCompareChanges(compareResult), [compareResult]);
  const selectedCompareItem = selectCompareChange(compareChanges, selectedCompareChange);
  const mergeConflicts = useMemo(() => collectMergeConflicts(mergeAnalysisResult, mergeResolutionResult), [mergeAnalysisResult, mergeResolutionResult]);
  const selectedMergeConflict = selectMergeConflict(mergeConflicts, selectedConflict);
  const currentMergeSummary = mergeResolutionResult ?? mergeAnalysisResult;

  const heroSummary = useMemo(() => {
    if (compareResult) {
      return `Similarity ${(compareResult.similarityScore * 100).toFixed(0)}% with ${compareResult.modifiedNodes.length} modified nodes and ${compareResult.modifiedEdges.length} modified edges.`;
    }

    if (mergeResolutionResult) {
      return mergeResolutionResult.isFullyResolved
        ? `Merge resolved with ${mergeResolutionResult.appliedNodeResolutions.length + mergeResolutionResult.appliedEdgeResolutions.length} applied decisions.`
        : `Merge still has ${mergeResolutionResult.remainingNodeConflicts.length + mergeResolutionResult.remainingEdgeConflicts.length} pending conflicts.`;
    }

    if (mergeAnalysisResult) {
      return mergeAnalysisResult.hasConflicts
        ? `Merge analysis found ${mergeAnalysisResult.nodeConflicts.length + mergeAnalysisResult.edgeConflicts.length} conflicts.`
        : "Merge analysis can be applied without conflicts.";
    }

    return "Track diagram changes, inspect semantic diffs, and resolve merge conflicts like an IDE.";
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
  }

  function parseJson(value: string): unknown {
    return JSON.parse(value) as unknown;
  }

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
            <div className="grid min-h-[calc(100vh-2rem)] grid-cols-1 gap-4 2xl:grid-cols-[minmax(0,0.95fr)_minmax(0,1.05fr)]">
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
                  <h2 className="text-lg font-semibold text-slate-50">Change Explorer</h2>
                </div>

                {compareResult ? (
                  <>
                    <div className="grid grid-cols-2 gap-3 lg:grid-cols-4">
                      <Metric label="Similarity" value={`${(compareResult.similarityScore * 100).toFixed(0)}%`} />
                      <Metric label="Modified Nodes" value={String(compareResult.modifiedNodes.length)} />
                      <Metric label="Added Nodes" value={String(compareResult.addedNodes.length)} />
                      <Metric label="Removed Nodes" value={String(compareResult.removedNodes.length)} />
                    </div>

                    <div className="grid min-h-[420px] grid-cols-1 gap-4 xl:grid-cols-[300px_minmax(0,1fr)]">
                      <div className="space-y-3 overflow-auto rounded-[24px] border border-white/10 bg-slate-950/70 p-3">
                        <ChangeListSection title="Modified Nodes" count={compareResult.modifiedNodes.length}>
                          {compareResult.modifiedNodes.map((item, index) => (
                            <SelectableRow
                              key={item.matchKey}
                              active={selectedCompareChange?.kind === "node" && selectedCompareChange.index === index}
                              onClick={() => setSelectedCompareChange({ kind: "node", index })}
                              title={item.right.label ?? item.right.id}
                              subtitle={`${item.changes.length} field changes`}
                              badge={item.matchType}
                            />
                          ))}
                        </ChangeListSection>

                        <ChangeListSection title="Modified Edges" count={compareResult.modifiedEdges.length}>
                          {compareResult.modifiedEdges.map((item, index) => (
                            <SelectableRow
                              key={item.matchKey}
                              active={selectedCompareChange?.kind === "edge" && selectedCompareChange.index === index}
                              onClick={() => setSelectedCompareChange({ kind: "edge", index })}
                              title={item.right.label ?? `${item.right.sourceId} → ${item.right.targetId}`}
                              subtitle={`${item.changes.length} field changes`}
                              badge={item.matchType}
                            />
                          ))}
                        </ChangeListSection>

                        <ChangeListSection title="Added Nodes" count={compareResult.addedNodes.length}>
                          {compareResult.addedNodes.map((item) => (
                            <SimpleEntityRow key={item.id} title={item.label ?? item.id} subtitle={item.type} tone="green" />
                          ))}
                        </ChangeListSection>

                        <ChangeListSection title="Removed Nodes" count={compareResult.removedNodes.length}>
                          {compareResult.removedNodes.map((item) => (
                            <SimpleEntityRow key={item.id} title={item.label ?? item.id} subtitle={item.type} tone="rose" />
                          ))}
                        </ChangeListSection>
                      </div>

                      <div className="min-w-0 rounded-[24px] border border-white/10 bg-slate-950/70 p-4">
                        {selectedCompareItem ? (
                          <DiffInspector
                            title={getCompareItemTitle(selectedCompareItem)}
                            subtitle={`Match ${selectedCompareItem.matchType} • score ${selectedCompareItem.score.toFixed(2)}`}
                            left={selectedCompareItem.left}
                            right={selectedCompareItem.right}
                            changes={selectedCompareItem.changes}
                          />
                        ) : (
                          <EmptyState
                            title="No modified element selected"
                            body="Run a comparison and choose a modified node or edge to inspect the semantic diff side by side."
                          />
                        )}
                      </div>
                    </div>

                    <details className="rounded-[24px] border border-white/10 bg-slate-950/60 p-4">
                      <summary className="cursor-pointer text-sm font-semibold text-slate-200">Raw response</summary>
                      <pre className="mt-4 overflow-auto text-sm text-slate-200">{JSON.stringify(compareResult, null, 2)}</pre>
                    </details>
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
            <div className="grid min-h-[calc(100vh-2rem)] grid-cols-1 gap-4 2xl:grid-cols-[minmax(0,0.95fr)_minmax(0,1.05fr)]">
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
                  <h2 className="text-lg font-semibold text-slate-50">Merge Workbench</h2>
                </div>

                {currentMergeSummary ? (
                  <>
                    <div className="grid grid-cols-2 gap-3 lg:grid-cols-4">
                      <Metric
                        label="Conflicts"
                        value={String(
                          ("nodeConflicts" in currentMergeSummary ? currentMergeSummary.nodeConflicts.length : currentMergeSummary.remainingNodeConflicts.length) +
                            ("edgeConflicts" in currentMergeSummary ? currentMergeSummary.edgeConflicts.length : currentMergeSummary.remainingEdgeConflicts.length),
                        )}
                      />
                      <Metric
                        label="Node Conflicts"
                        value={String("nodeConflicts" in currentMergeSummary ? currentMergeSummary.nodeConflicts.length : currentMergeSummary.remainingNodeConflicts.length)}
                      />
                      <Metric
                        label="Edge Conflicts"
                        value={String("edgeConflicts" in currentMergeSummary ? currentMergeSummary.edgeConflicts.length : currentMergeSummary.remainingEdgeConflicts.length)}
                      />
                      <Metric
                        label="Resolved"
                        value={"isFullyResolved" in currentMergeSummary ? (currentMergeSummary.isFullyResolved ? "Yes" : "Partial") : currentMergeSummary.hasConflicts ? "Pending" : "Clean"}
                      />
                    </div>

                    <div className="grid min-h-[420px] grid-cols-1 gap-4 xl:grid-cols-[300px_minmax(0,1fr)]">
                      <div className="space-y-3 overflow-auto rounded-[24px] border border-white/10 bg-slate-950/70 p-3">
                        <ChangeListSection title="Node Conflicts" count={mergeConflicts.nodes.length}>
                          {mergeConflicts.nodes.map((conflict, index) => (
                            <SelectableRow
                              key={conflict.elementKey}
                              active={selectedConflict?.kind === "node" && selectedConflict.index === index}
                              onClick={() => setSelectedConflict({ kind: "node", index })}
                              title={conflict.leftNode?.label ?? conflict.rightNode?.label ?? conflict.elementKey}
                              subtitle={conflict.reason}
                              badge={`${conflict.differences.length} diffs`}
                            />
                          ))}
                        </ChangeListSection>

                        <ChangeListSection title="Edge Conflicts" count={mergeConflicts.edges.length}>
                          {mergeConflicts.edges.map((conflict, index) => (
                            <SelectableRow
                              key={conflict.elementKey}
                              active={selectedConflict?.kind === "edge" && selectedConflict.index === index}
                              onClick={() => setSelectedConflict({ kind: "edge", index })}
                              title={conflict.leftEdge?.label ?? conflict.rightEdge?.label ?? conflict.elementKey}
                              subtitle={conflict.reason}
                              badge={`${conflict.differences.length} diffs`}
                            />
                          ))}
                        </ChangeListSection>

                        {"appliedNodeResolutions" in currentMergeSummary && currentMergeSummary.appliedNodeResolutions.length > 0 && (
                          <ChangeListSection title="Applied Decisions" count={currentMergeSummary.appliedNodeResolutions.length + currentMergeSummary.appliedEdgeResolutions.length}>
                            {currentMergeSummary.appliedNodeResolutions.concat(currentMergeSummary.appliedEdgeResolutions).map((item, index) => (
                              <SimpleEntityRow
                                key={`${item.elementKey}-${item.propertyName ?? "all"}-${index}`}
                                title={item.propertyName ?? item.elementKey}
                                subtitle={`${item.strategy} from ${item.elementKey}`}
                                tone="emerald"
                              />
                            ))}
                          </ChangeListSection>
                        )}
                      </div>

                      <div className="min-w-0 rounded-[24px] border border-white/10 bg-slate-950/70 p-4">
                        {selectedMergeConflict ? (
                          <ConflictInspector conflict={selectedMergeConflict} />
                        ) : (
                          <EmptyState
                            title="No conflict selected"
                            body="Analyze a merge and choose a conflict from the left panel to inspect differences and resolution options."
                          />
                        )}
                      </div>
                    </div>

                    <details className="rounded-[24px] border border-white/10 bg-slate-950/60 p-4">
                      <summary className="cursor-pointer text-sm font-semibold text-slate-200">Raw merge response</summary>
                      <pre className="mt-4 overflow-auto text-sm text-slate-200">{JSON.stringify(currentMergeSummary, null, 2)}</pre>
                    </details>
                  </>
                ) : (
                  <EmptyState
                    title="No merge action executed yet"
                    body="Analyze or resolve a merge payload to inspect conflicts, applied decisions, and the resulting diagram."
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

                    <div className="grid grid-cols-2 gap-3 xl:grid-cols-4">
                      {buildHistoryMetrics(selectedHistoryEntry.metrics ?? {}).map((item) => (
                        <Metric key={item.label} label={item.label} value={item.value} />
                      ))}
                    </div>

                    <div className="grid gap-4 xl:grid-cols-2">
                      <section className="min-w-0 rounded-[24px] border border-white/10 bg-slate-950/90 p-4">
                        <h3 className="mb-3 text-sm font-semibold uppercase tracking-[0.16em] text-slate-300">Request</h3>
                        <pre className="overflow-auto text-sm text-slate-200">{prettyJson(selectedHistoryEntry.requestJson)}</pre>
                      </section>
                      <section className="min-w-0 rounded-[24px] border border-white/10 bg-slate-950/90 p-4">
                        <h3 className="mb-3 text-sm font-semibold uppercase tracking-[0.16em] text-slate-300">Response</h3>
                        <pre className="overflow-auto text-sm text-slate-200">{prettyJson(selectedHistoryEntry.responseJson)}</pre>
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

function collectMergeConflicts(
  analysis: DiagramMergeAnalysisResult | null,
  resolution: DiagramMergeResolutionResult | null,
): { nodes: NodeMergeConflict[]; edges: EdgeMergeConflict[] } {
  if (resolution) {
    return {
      nodes: resolution.remainingNodeConflicts,
      edges: resolution.remainingEdgeConflicts,
    };
  }

  return {
    nodes: analysis?.nodeConflicts ?? [],
    edges: analysis?.edgeConflicts ?? [],
  };
}

function initialConflictSelection(result: DiagramMergeAnalysisResult | DiagramMergeResolutionResult): ConflictSelection {
  if ("nodeConflicts" in result && result.nodeConflicts.length > 0) {
    return { kind: "node", index: 0 };
  }

  if ("remainingNodeConflicts" in result && result.remainingNodeConflicts.length > 0) {
    return { kind: "node", index: 0 };
  }

  const edges = "edgeConflicts" in result ? result.edgeConflicts : result.remainingEdgeConflicts;
  return edges.length > 0 ? { kind: "edge", index: 0 } : null;
}

function selectMergeConflict(
  conflicts: { nodes: NodeMergeConflict[]; edges: EdgeMergeConflict[] },
  selection: ConflictSelection,
): NodeMergeConflict | EdgeMergeConflict | null {
  if (!selection) {
    return conflicts.nodes[0] ?? conflicts.edges[0] ?? null;
  }

  return selection.kind === "node"
    ? conflicts.nodes[selection.index] ?? null
    : conflicts.edges[selection.index] ?? null;
}

function collectCompareChanges(result: DiagramComparisonResult | null): {
  nodes: DiagramComparisonResult["modifiedNodes"];
  edges: DiagramComparisonResult["modifiedEdges"];
} {
  return {
    nodes: result?.modifiedNodes ?? [],
    edges: result?.modifiedEdges ?? [],
  };
}

function initialCompareSelection(result: DiagramComparisonResult): CompareSelection {
  if (result.modifiedNodes.length > 0) {
    return { kind: "node", index: 0 };
  }

  return result.modifiedEdges.length > 0 ? { kind: "edge", index: 0 } : null;
}

function selectCompareChange(
  changes: {
    nodes: DiagramComparisonResult["modifiedNodes"];
    edges: DiagramComparisonResult["modifiedEdges"];
  },
  selection: CompareSelection,
) {
  if (!selection) {
    return changes.nodes[0] ?? changes.edges[0] ?? null;
  }

  return selection.kind === "node"
    ? changes.nodes[selection.index] ?? null
    : changes.edges[selection.index] ?? null;
}

function getCompareItemTitle(item: DiagramComparisonResult["modifiedNodes"][number] | DiagramComparisonResult["modifiedEdges"][number]) {
  return "sourceId" in item.right
    ? item.right.label ?? `${item.right.sourceId} → ${item.right.targetId}`
    : item.right.label ?? item.right.id;
}

function buildHistoryMetrics(metrics: object) {
  return Object.entries(metrics)
    .filter(([, value]) => value !== null && value !== undefined)
    .slice(0, 4)
    .map(([key, value]) => ({
      label: humanizeMetricLabel(key),
      value: typeof value === "boolean" ? (value ? "Yes" : "No") : String(value),
    }));
}

function humanizeMetricLabel(value: string) {
  return value
    .replace(/([A-Z])/g, " $1")
    .replace(/^./, (letter) => letter.toUpperCase());
}

function prettyJson(value: string) {
  try {
    return JSON.stringify(JSON.parse(value) as unknown, null, 2);
  } catch {
    return value;
  }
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

function ChangeListSection({
  title,
  count,
  children,
}: {
  title: string;
  count: number;
  children: React.ReactNode;
}) {
  return (
    <section className="space-y-2">
      <div className="flex items-center justify-between">
        <h3 className="text-xs font-semibold uppercase tracking-[0.16em] text-slate-400">{title}</h3>
        <span className="rounded-full bg-white/6 px-2 py-1 text-[11px] text-slate-300">{count}</span>
      </div>
      {count > 0 ? children : <p className="text-sm text-slate-500">Nothing to show.</p>}
    </section>
  );
}

function SelectableRow({
  active,
  onClick,
  title,
  subtitle,
  badge,
}: {
  active: boolean;
  onClick: () => void;
  title: string;
  subtitle: string;
  badge: string;
}) {
  return (
    <button
      className={`w-full rounded-2xl border px-3 py-3 text-left transition ${
        active
          ? "border-orange-300/40 bg-orange-400/10"
          : "border-white/8 bg-white/[0.03] hover:border-orange-300/25 hover:bg-white/[0.06]"
      }`}
      onClick={onClick}
    >
      <div className="flex items-start justify-between gap-3">
        <div>
          <strong className="block text-sm text-slate-50">{title}</strong>
          <p className="mt-1 text-xs text-slate-400">{subtitle}</p>
        </div>
        <span className="rounded-full bg-white/8 px-2 py-1 text-[11px] uppercase tracking-[0.12em] text-slate-300">{badge}</span>
      </div>
    </button>
  );
}

function SimpleEntityRow({
  title,
  subtitle,
  tone,
}: {
  title: string;
  subtitle: string;
  tone: "green" | "rose" | "emerald";
}) {
  const toneClass =
    tone === "green"
      ? "border-emerald-400/20 bg-emerald-400/10 text-emerald-100"
      : tone === "emerald"
        ? "border-teal-400/20 bg-teal-400/10 text-teal-100"
        : "border-rose-400/20 bg-rose-400/10 text-rose-100";

  return (
    <div className={`rounded-2xl border px-3 py-3 ${toneClass}`}>
      <strong className="block text-sm">{title}</strong>
      <p className="mt-1 text-xs opacity-80">{subtitle}</p>
    </div>
  );
}

function DiffInspector({
  title,
  subtitle,
  left,
  right,
  changes,
}: {
  title: string;
  subtitle: string;
  left: DiagramNode | DiagramEdge;
  right: DiagramNode | DiagramEdge;
  changes: PropertyChange[];
}) {
  return (
    <div className="grid gap-4">
      <div>
        <h3 className="text-lg font-semibold text-slate-50">{title}</h3>
        <p className="text-sm text-slate-400">{subtitle}</p>
      </div>

      <div className="grid gap-4 xl:grid-cols-2">
        <EntitySnapshot title="Previous" entity={left} />
        <EntitySnapshot title="Current" entity={right} />
      </div>

      <div className="rounded-[20px] border border-white/10 bg-slate-950/80 p-4">
        <h4 className="text-sm font-semibold uppercase tracking-[0.16em] text-slate-300">Changed fields</h4>
        <div className="mt-3 space-y-3">
          {changes.map((change) => (
            <PropertyDiffRow key={change.propertyName} change={change} />
          ))}
        </div>
      </div>
    </div>
  );
}

function ConflictInspector({ conflict }: { conflict: NodeMergeConflict | EdgeMergeConflict }) {
  const leftEntity = isNodeConflict(conflict) ? conflict.leftNode : conflict.leftEdge;
  const rightEntity = isNodeConflict(conflict) ? conflict.rightNode : conflict.rightEdge;
  const baseEntity = isNodeConflict(conflict) ? conflict.baseNode : conflict.baseEdge;

  return (
    <div className="grid gap-4">
      <div>
        <h3 className="text-lg font-semibold text-slate-50">{conflict.elementKey}</h3>
        <p className="mt-1 text-sm text-slate-400">{conflict.reason}</p>
      </div>

      <div className="grid gap-4 xl:grid-cols-3">
        <EntitySnapshot title="Base" entity={baseEntity ?? null} />
        <EntitySnapshot title="Left" entity={leftEntity ?? null} />
        <EntitySnapshot title="Right" entity={rightEntity ?? null} />
      </div>

      <div className="rounded-[20px] border border-white/10 bg-slate-950/80 p-4">
        <h4 className="text-sm font-semibold uppercase tracking-[0.16em] text-slate-300">Field conflicts</h4>
        <div className="mt-3 space-y-3">
          {conflict.differences.map((change) => (
            <PropertyDiffRow key={change.propertyName} change={change} />
          ))}
        </div>
      </div>

      <div className="rounded-[20px] border border-white/10 bg-slate-950/80 p-4">
        <h4 className="text-sm font-semibold uppercase tracking-[0.16em] text-slate-300">Resolution options</h4>
        <div className="mt-3 grid gap-3 lg:grid-cols-2">
          {conflict.options.map((option) => (
            <OptionCard key={option.strategy} option={option} />
          ))}
        </div>
      </div>
    </div>
  );
}

function EntitySnapshot({
  title,
  entity,
}: {
  title: string;
  entity: DiagramNode | DiagramEdge | null;
}) {
  if (!entity) {
    return (
      <div className="rounded-[20px] border border-dashed border-white/10 bg-white/[0.02] p-4">
        <h4 className="text-sm font-semibold uppercase tracking-[0.16em] text-slate-300">{title}</h4>
        <p className="mt-3 text-sm text-slate-500">No entity available.</p>
      </div>
    );
  }

  const entries = buildEntityEntries(entity);

  return (
    <div className="rounded-[20px] border border-white/10 bg-slate-950/80 p-4">
      <h4 className="text-sm font-semibold uppercase tracking-[0.16em] text-slate-300">{title}</h4>
      <div className="mt-3 space-y-2">
        {entries.map(([key, value]) => (
          <div key={key} className="rounded-2xl border border-white/6 bg-white/[0.03] px-3 py-2">
            <span className="block text-[11px] uppercase tracking-[0.14em] text-slate-500">{key}</span>
            <strong className="break-all text-sm font-medium text-slate-100">{value}</strong>
          </div>
        ))}
      </div>
    </div>
  );
}

function buildEntityEntries(entity: DiagramNode | DiagramEdge): Array<[string, string]> {
  const baseEntries: Array<[string, string]> = [
    ["id", entity.id],
    ["type", entity.type],
  ];

  if ("sourceId" in entity) {
    baseEntries.push(["sourceId", entity.sourceId], ["targetId", entity.targetId]);
  }

  if (entity.label) {
    baseEntries.push(["label", entity.label]);
  }

  Object.entries(entity.properties).forEach(([key, value]) => {
    baseEntries.push([`properties.${key}`, value ?? "null"]);
  });

  return baseEntries;
}

function isNodeConflict(conflict: NodeMergeConflict | EdgeMergeConflict): conflict is NodeMergeConflict {
  return "baseNode" in conflict;
}

function PropertyDiffRow({ change }: { change: PropertyChange }) {
  return (
    <div className="grid gap-2 rounded-2xl border border-white/8 bg-white/[0.03] p-3 lg:grid-cols-[180px_minmax(0,1fr)_minmax(0,1fr)]">
      <div className="text-xs font-semibold uppercase tracking-[0.16em] text-slate-400">{change.propertyName}</div>
      <ValuePill label="Left" value={change.leftValue} tone="amber" />
      <ValuePill label="Right" value={change.rightValue} tone="sky" />
    </div>
  );
}

function ValuePill({
  label,
  value,
  tone,
}: {
  label: string;
  value: string | null | undefined;
  tone: "amber" | "sky";
}) {
  const toneClass = tone === "amber" ? "border-amber-400/20 bg-amber-400/10" : "border-sky-400/20 bg-sky-400/10";

  return (
    <div className={`rounded-2xl border px-3 py-2 ${toneClass}`}>
      <span className="block text-[11px] uppercase tracking-[0.14em] text-slate-400">{label}</span>
      <strong className="break-all text-sm text-slate-100">{value ?? "null"}</strong>
    </div>
  );
}

function OptionCard({ option }: { option: ConflictResolutionOption }) {
  return (
    <div
      className={`rounded-2xl border px-3 py-3 ${
        option.isRecommended
          ? "border-emerald-400/25 bg-emerald-400/10"
          : "border-white/8 bg-white/[0.03]"
      }`}
    >
      <div className="flex items-center justify-between gap-3">
        <strong className="text-sm text-slate-50">{option.strategy}</strong>
        {option.isRecommended && (
          <span className="rounded-full bg-emerald-300/20 px-2 py-1 text-[11px] uppercase tracking-[0.14em] text-emerald-100">
            Recommended
          </span>
        )}
      </div>
      <p className="mt-2 text-sm text-slate-400">{option.description}</p>
    </div>
  );
}

export default App;
