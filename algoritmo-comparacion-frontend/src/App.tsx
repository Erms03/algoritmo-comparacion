import { useMemo, useState } from "react";
import type { ViewMode } from "./types";
import { Sidebar } from "./components/layout/Sidebar";
import { useCompareWorkbench } from "./hooks/useCompareWorkbench";
import { useHistoryPanel } from "./hooks/useHistoryPanel";
import { useMergeWorkbench } from "./hooks/useMergeWorkbench";
import { CompareView } from "./views/CompareView";
import { HistoryView } from "./views/HistoryView";
import { MergeView } from "./views/MergeView";

function App() {
  const [view, setView] = useState<ViewMode>("compare");
  const [status, setStatus] = useState("Ready");
  const [error, setError] = useState<string | null>(null);

  const historyPanel = useHistoryPanel();

  const mergeWorkbench = useMergeWorkbench({
    onAnalyzeStart: () => {
      setStatus("Analyzing merge conflict graph...");
      setError(null);
    },
    onResolveStart: () => {
      setStatus("Applying chosen merge strategies...");
      setError(null);
    },
    onRecommendedStart: () => {
      setStatus("Applying recommended resolution plan...");
      setError(null);
    },
    onAnalyzeSuccess: () => {
      setView("merge");
      setStatus("Merge analysis completed");
    },
    onResolveSuccess: () => {
      setView("merge");
      setStatus("Manual merge resolution completed");
    },
    onRecommendedSuccess: () => {
      setView("merge");
      setStatus("Recommended merge resolution completed");
    },
    onError: handleMutationError,
  });

  const compareWorkbench = useCompareWorkbench({
    onStart: () => {
      setStatus("Running semantic comparison...");
      setError(null);
    },
    onSuccess: () => {
      setView("compare");
      setStatus("Comparison completed");
    },
    onAfterCompare: () => {
      mergeWorkbench.resetWorkbench();
    },
    onError: handleMutationError,
  });

  const busy = compareWorkbench.isPending || mergeWorkbench.isPending || historyPanel.isFetching;

  const heroSummary = useMemo(() => {
    if (compareWorkbench.compareResult) {
      return `Similarity ${(compareWorkbench.compareResult.similarityScore * 100).toFixed(0)}% with ${compareWorkbench.compareResult.modifiedNodes.length} modified nodes and ${compareWorkbench.compareResult.modifiedEdges.length} modified edges.`;
    }

    if (mergeWorkbench.currentMergeSummary && "resolvedDiagram" in mergeWorkbench.currentMergeSummary) {
      return mergeWorkbench.currentMergeSummary.isFullyResolved
        ? `Merge resolved with ${mergeWorkbench.currentMergeSummary.appliedNodeResolutions.length + mergeWorkbench.currentMergeSummary.appliedEdgeResolutions.length} applied decisions.`
        : `Merge still has ${mergeWorkbench.currentMergeSummary.remainingNodeConflicts.length + mergeWorkbench.currentMergeSummary.remainingEdgeConflicts.length} pending conflicts.`;
    }

    if (mergeWorkbench.currentMergeSummary) {
      return mergeWorkbench.currentMergeSummary.hasConflicts
        ? `Merge analysis found ${mergeWorkbench.currentMergeSummary.nodeConflicts.length + mergeWorkbench.currentMergeSummary.edgeConflicts.length} conflicts.`
        : "Merge analysis can be applied without conflicts.";
    }

    return "Track diagram changes, inspect semantic diffs, and resolve merge conflicts like an IDE.";
  }, [compareWorkbench.compareResult, mergeWorkbench.currentMergeSummary]);

  function handleMutationError(reason: unknown) {
    setError(reason instanceof Error ? reason.message : "Unexpected error");
    setStatus("Failed");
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
          historyItems={historyPanel.historyItems}
          selectedHistoryId={historyPanel.selectedHistoryId}
          onSelectHistory={(id) => {
            historyPanel.setSelectedHistoryId(id);
            setView("history");
          }}
          onRefreshHistory={historyPanel.refreshHistory}
          historyFilterField={historyPanel.historyFilterForm.register("operationType")}
          onSubmitHistoryFilter={historyPanel.applyHistoryFilter}
        />

        <main className="p-4">
          {view === "compare" && (
            <CompareView
              busy={busy}
              payloadField={compareWorkbench.compareForm.register("payload")}
              onReset={compareWorkbench.resetPayload}
              onRunCompare={compareWorkbench.runCompare}
              compareResult={compareWorkbench.compareResult}
              selectedCompareChange={compareWorkbench.selectedCompareChange}
              selectedCompareItem={compareWorkbench.selectedCompareItem}
              onSelectCompareChange={compareWorkbench.setSelectedCompareChange}
            />
          )}

          {view === "merge" && (
            <MergeView
              busy={busy}
              payloadField={mergeWorkbench.mergeForm.register("payload")}
              onReset={mergeWorkbench.resetPayload}
              onAnalyze={mergeWorkbench.runAnalyze}
              onResolveRecommended={mergeWorkbench.runRecommended}
              onResolveManual={mergeWorkbench.runResolve}
              mergeConflicts={mergeWorkbench.mergeConflicts}
              currentMergeSummary={mergeWorkbench.currentMergeSummary}
              selectedConflict={mergeWorkbench.selectedConflict}
              selectedMergeConflict={mergeWorkbench.selectedMergeConflict}
              onSelectConflict={mergeWorkbench.setSelectedConflict}
              nodeResolutionChoices={mergeWorkbench.nodeResolutionChoices}
              edgeResolutionChoices={mergeWorkbench.edgeResolutionChoices}
              onSelectNodePropertyStrategy={mergeWorkbench.selectNodePropertyStrategy}
              onSelectNodeElementStrategy={mergeWorkbench.selectNodeElementStrategy}
              onSelectEdgePropertyStrategy={mergeWorkbench.selectEdgePropertyStrategy}
              onSelectEdgeElementStrategy={mergeWorkbench.selectEdgeElementStrategy}
              mergePayloadPreview={mergeWorkbench.mergePayloadPreview}
            />
          )}

          {view === "history" && (
            <HistoryView
              busy={busy}
              selectedHistoryEntry={historyPanel.selectedHistoryEntry}
              onRefreshHistory={historyPanel.refreshHistory}
            />
          )}
        </main>
      </div>
    </div>
  );
}

export default App;
