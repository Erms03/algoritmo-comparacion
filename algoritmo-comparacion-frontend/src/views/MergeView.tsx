import type { UseFormRegisterReturn } from "react-hook-form";
import type { ConflictSelection } from "../lib/workbench";
import type {
  ConflictResolutionChoiceDraft,
  DiagramModel,
  DiagramMergeAnalysisResult,
  DiagramMergeResolutionResult,
  EdgeMergeConflict,
  MergeResolutionStrategy,
  NodeMergeConflict,
} from "../types";
import { ConflictInspector } from "../components/inspectors/ConflictInspector";
import { DiagramOverviewComparison } from "../components/inspectors/DiagramOverviewComparison";
import { ChangeListSection } from "../components/ui/ChangeListSection";
import { EmptyState } from "../components/ui/EmptyState";
import { Metric } from "../components/ui/Metric";
import { SelectableRow } from "../components/ui/SelectableRow";
import { SimpleEntityRow } from "../components/ui/SimpleEntityRow";

type MergeViewProps = {
  busy: boolean;
  payloadField: UseFormRegisterReturn<"payload">;
  onReset: () => void;
  onAnalyze: () => void;
  onResolveRecommended: () => void;
  onResolveManual: () => void;
  mergeConflicts: { nodes: NodeMergeConflict[]; edges: EdgeMergeConflict[] };
  currentMergeSummary: DiagramMergeAnalysisResult | DiagramMergeResolutionResult | null;
  selectedConflict: ConflictSelection;
  selectedMergeConflict: NodeMergeConflict | EdgeMergeConflict | null;
  onSelectConflict: (selection: ConflictSelection) => void;
  nodeResolutionChoices: ConflictResolutionChoiceDraft[];
  edgeResolutionChoices: ConflictResolutionChoiceDraft[];
  onSelectNodePropertyStrategy: (elementKey: string, propertyName: string, strategy: MergeResolutionStrategy) => void;
  onSelectNodeElementStrategy: (elementKey: string, strategy: MergeResolutionStrategy) => void;
  onSelectEdgePropertyStrategy: (elementKey: string, propertyName: string, strategy: MergeResolutionStrategy) => void;
  onSelectEdgeElementStrategy: (elementKey: string, strategy: MergeResolutionStrategy) => void;
  mergePayloadPreview: Partial<{
    base: DiagramModel;
    left: DiagramModel;
    right: DiagramModel;
  }> | null;
};

export function MergeView({
  busy,
  payloadField,
  onReset,
  onAnalyze,
  onResolveRecommended,
  onResolveManual,
  mergeConflicts,
  currentMergeSummary,
  selectedConflict,
  selectedMergeConflict,
  onSelectConflict,
  nodeResolutionChoices,
  edgeResolutionChoices,
  onSelectNodePropertyStrategy,
  onSelectNodeElementStrategy,
  onSelectEdgePropertyStrategy,
  onSelectEdgeElementStrategy,
  mergePayloadPreview,
}: MergeViewProps) {
  const selectedDecisionsCount = nodeResolutionChoices.length + edgeResolutionChoices.length;
  const resultDiagram = currentMergeSummary
    ? "resolvedDiagram" in currentMergeSummary
      ? currentMergeSummary.resolvedDiagram
      : currentMergeSummary.mergedDiagram
    : null;
  const resultLabel = currentMergeSummary && "resolvedDiagram" in currentMergeSummary ? "Resolved" : "Merge Candidate";

  return (
    <div className="grid min-h-[calc(100vh-2rem)] grid-cols-1 gap-4 2xl:grid-cols-[minmax(0,0.95fr)_minmax(0,1.05fr)]">
      <section className="flex min-w-0 flex-col gap-4 rounded-[28px] border border-white/10 bg-slate-950/80 p-4 shadow-2xl shadow-black/20">
        <div className="flex flex-wrap items-center justify-between gap-3">
          <h2 className="text-lg font-semibold text-slate-50">Merge Payload</h2>
          <div className="flex flex-wrap gap-2">
            <button
              className="rounded-full border border-white/10 px-4 py-2 text-sm text-slate-200 transition hover:border-orange-300/50"
              onClick={onReset}
              type="button"
            >
              Reset
            </button>
            <button
              className="rounded-full border border-white/10 px-4 py-2 text-sm text-slate-200 transition hover:border-orange-300/50"
              onClick={onAnalyze}
              type="button"
              disabled={busy}
            >
              Analyze
            </button>
            <button
              className="rounded-full border border-white/10 px-4 py-2 text-sm text-slate-200 transition hover:border-orange-300/50"
              onClick={onResolveRecommended}
              type="button"
              disabled={busy}
            >
              Resolve Recommended
            </button>
            <button
              className="rounded-full bg-linear-to-r from-orange-400 to-amber-300 px-4 py-2 text-sm font-semibold text-slate-950 transition hover:brightness-110"
              onClick={onResolveManual}
              type="button"
              disabled={busy}
            >
              Resolve Manual {selectedDecisionsCount > 0 ? `(${selectedDecisionsCount})` : ""}
            </button>
          </div>
        </div>

        <textarea
          {...payloadField}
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

            <DiagramOverviewComparison
              base={mergePayloadPreview?.base}
              left={mergePayloadPreview?.left}
              right={mergePayloadPreview?.right}
              result={resultDiagram}
              resultLabel={resultLabel}
            />

            <div className="grid min-h-[420px] grid-cols-1 gap-4 xl:grid-cols-[300px_minmax(0,1fr)]">
              <div className="space-y-3 overflow-auto rounded-[24px] border border-white/10 bg-slate-950/70 p-3">
                <ChangeListSection title="Node Conflicts" count={mergeConflicts.nodes.length}>
                  {mergeConflicts.nodes.map((conflict, index) => (
                    <SelectableRow
                      key={conflict.elementKey}
                      active={selectedConflict?.kind === "node" && selectedConflict.index === index}
                      onClick={() => onSelectConflict({ kind: "node", index })}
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
                      onClick={() => onSelectConflict({ kind: "edge", index })}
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

                {selectedDecisionsCount > 0 && (
                  <ChangeListSection title="Draft Decisions" count={selectedDecisionsCount}>
                    {nodeResolutionChoices.concat(edgeResolutionChoices).map((item, index) => (
                      <SimpleEntityRow
                        key={`${item.elementKey}-${item.propertyName ?? "all"}-${index}`}
                        title={item.propertyName ?? item.elementKey}
                        subtitle={`${item.strategy} for ${item.elementKey}`}
                        tone="emerald"
                      />
                    ))}
                  </ChangeListSection>
                )}
              </div>

              <div className="min-w-0 rounded-[24px] border border-white/10 bg-slate-950/70 p-4">
                {selectedMergeConflict ? (
                  <ConflictInspector
                    conflict={selectedMergeConflict}
                    selectedChoices={isNodeConflict(selectedMergeConflict) ? nodeResolutionChoices : edgeResolutionChoices}
                    onSelectPropertyStrategy={(elementKey, propertyName, strategy) =>
                      isNodeConflict(selectedMergeConflict)
                        ? onSelectNodePropertyStrategy(elementKey, propertyName, strategy)
                        : onSelectEdgePropertyStrategy(elementKey, propertyName, strategy)
                    }
                    onSelectElementStrategy={(elementKey, strategy) =>
                      isNodeConflict(selectedMergeConflict)
                        ? onSelectNodeElementStrategy(elementKey, strategy)
                        : onSelectEdgeElementStrategy(elementKey, strategy)
                    }
                  />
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
  );
}

function isNodeConflict(conflict: NodeMergeConflict | EdgeMergeConflict): conflict is NodeMergeConflict {
  return "baseNode" in conflict;
}
