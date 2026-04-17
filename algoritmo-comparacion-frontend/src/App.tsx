import { useMemo, useState } from "react";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { useForm } from "react-hook-form";
import { analyzeMerge, compare, getHistoryEntry, listHistory, resolveMerge, resolveMergeRecommended } from "./api";
import { compareSeed, mergeSeed } from "./constants/seeds";
import { buildManualResolvePayload, extractMergeSourceDiagrams, upsertResolutionChoice } from "./lib/mergeResolution";
import {
  type CompareSelection,
  type ConflictSelection,
  collectCompareChanges,
  collectMergeConflicts,
  initialCompareSelection,
  initialConflictSelection,
  selectCompareChange,
  selectMergeConflict,
} from "./lib/workbench";
import type {
  ConflictResolutionChoiceDraft,
  DiagramComparisonResult,
  DiagramMergeAnalysisResult,
  DiagramMergeResolutionResult,
  MergeResolutionStrategy,
  ViewMode,
} from "./types";
import { Sidebar } from "./components/layout/Sidebar";
import { CompareView } from "./views/CompareView";
import { HistoryView } from "./views/HistoryView";
import { MergeView } from "./views/MergeView";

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
  const [selectedConflict, setSelectedConflict] = useState<ConflictSelection>(null);
  const [selectedCompareChange, setSelectedCompareChange] = useState<CompareSelection>(null);
  const [nodeResolutionChoices, setNodeResolutionChoices] = useState<ConflictResolutionChoiceDraft[]>([]);
  const [edgeResolutionChoices, setEdgeResolutionChoices] = useState<ConflictResolutionChoiceDraft[]>([]);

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
      setNodeResolutionChoices([]);
      setEdgeResolutionChoices([]);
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
      setNodeResolutionChoices([]);
      setEdgeResolutionChoices([]);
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
      setNodeResolutionChoices([]);
      setEdgeResolutionChoices([]);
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
      setNodeResolutionChoices([]);
      setEdgeResolutionChoices([]);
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
  const mergePayloadText = mergeForm.watch("payload");
  const mergePayloadPreview = useMemo(() => extractMergeSourceDiagrams(mergePayloadText), [mergePayloadText]);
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
    mergeResolveMutation.mutate(buildManualResolvePayload(parseJson(values.payload), nodeResolutionChoices, edgeResolutionChoices));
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

  function selectNodePropertyStrategy(elementKey: string, propertyName: string, strategy: MergeResolutionStrategy) {
    setNodeResolutionChoices((choices) =>
      upsertResolutionChoice(choices, {
        elementKey,
        propertyName,
        strategy,
      }),
    );
  }

  function selectNodeElementStrategy(elementKey: string, strategy: MergeResolutionStrategy) {
    setNodeResolutionChoices((choices) =>
      upsertResolutionChoice(choices, {
        elementKey,
        strategy,
      }),
    );
  }

  function selectEdgePropertyStrategy(elementKey: string, propertyName: string, strategy: MergeResolutionStrategy) {
    setEdgeResolutionChoices((choices) =>
      upsertResolutionChoice(choices, {
        elementKey,
        propertyName,
        strategy,
      }),
    );
  }

  function selectEdgeElementStrategy(elementKey: string, strategy: MergeResolutionStrategy) {
    setEdgeResolutionChoices((choices) =>
      upsertResolutionChoice(choices, {
        elementKey,
        strategy,
      }),
    );
  }

  return (
    <div className="min-h-screen bg-transparent text-slate-100">
      <div className="grid min-h-screen grid-cols-1 xl:grid-cols-[320px_minmax(0,1fr)]">
        <Sidebar
          view={view}
          onViewChange={setView}
          heroSummary={heroSummary}
          status={status}
          error={error}
          busy={busy}
          historyItems={historyItems}
          selectedHistoryId={selectedHistoryId}
          onSelectHistory={(id) => {
            setSelectedHistoryId(id);
            setView("history");
          }}
          onRefreshHistory={() => void historyQuery.refetch()}
          historyFilterField={historyFilterForm.register("operationType")}
          onSubmitHistoryFilter={historyFilterForm.handleSubmit(applyHistoryFilter)}
        />

        <main className="p-4">
          {view === "compare" && (
            <CompareView
              busy={busy}
              payloadField={compareForm.register("payload")}
              onReset={() => compareForm.reset({ payload: compareSeed })}
              onRunCompare={compareForm.handleSubmit(submitCompare)}
              compareResult={compareResult}
              selectedCompareChange={selectedCompareChange}
              selectedCompareItem={selectedCompareItem}
              onSelectCompareChange={setSelectedCompareChange}
            />
          )}

          {view === "merge" && (
            <MergeView
              busy={busy}
              payloadField={mergeForm.register("payload")}
              onReset={() => {
                mergeForm.reset({ payload: mergeSeed });
                setNodeResolutionChoices([]);
                setEdgeResolutionChoices([]);
              }}
              onAnalyze={mergeForm.handleSubmit(submitMergeAnalyze)}
              onResolveRecommended={mergeForm.handleSubmit(submitMergeRecommended)}
              onResolveManual={mergeForm.handleSubmit(submitMergeResolve)}
              mergeConflicts={mergeConflicts}
              currentMergeSummary={currentMergeSummary}
              selectedConflict={selectedConflict}
              selectedMergeConflict={selectedMergeConflict}
              onSelectConflict={setSelectedConflict}
              nodeResolutionChoices={nodeResolutionChoices}
              edgeResolutionChoices={edgeResolutionChoices}
              onSelectNodePropertyStrategy={selectNodePropertyStrategy}
              onSelectNodeElementStrategy={selectNodeElementStrategy}
              onSelectEdgePropertyStrategy={selectEdgePropertyStrategy}
              onSelectEdgeElementStrategy={selectEdgeElementStrategy}
              mergePayloadPreview={mergePayloadPreview}
            />
          )}

          {view === "history" && (
            <HistoryView
              busy={busy}
              selectedHistoryEntry={selectedHistoryEntry}
              onRefreshHistory={() => void historyQuery.refetch()}
            />
          )}
        </main>
      </div>
    </div>
  );
}

export default App;
