import type { UseFormRegisterReturn } from "react-hook-form";
import { getCompareItemTitle, type CompareSelection } from "../lib/workbench";
import type { DiagramComparisonResult } from "../types";
import { DiffInspector } from "../components/inspectors/DiffInspector";
import { ChangeListSection } from "../components/ui/ChangeListSection";
import { EmptyState } from "../components/ui/EmptyState";
import { Metric } from "../components/ui/Metric";
import { SelectableRow } from "../components/ui/SelectableRow";
import { SimpleEntityRow } from "../components/ui/SimpleEntityRow";

type CompareViewProps = {
  busy: boolean;
  payloadField: UseFormRegisterReturn<"payload">;
  onReset: () => void;
  onRunCompare: () => void;
  compareResult: DiagramComparisonResult | null;
  selectedCompareChange: CompareSelection;
  selectedCompareItem: DiagramComparisonResult["modifiedNodes"][number] | DiagramComparisonResult["modifiedEdges"][number] | null;
  onSelectCompareChange: (selection: CompareSelection) => void;
};

export function CompareView({
  busy,
  payloadField,
  onReset,
  onRunCompare,
  compareResult,
  selectedCompareChange,
  selectedCompareItem,
  onSelectCompareChange,
}: CompareViewProps) {
  return (
    <div className="grid min-h-[calc(100vh-2rem)] grid-cols-1 gap-4 2xl:grid-cols-[minmax(0,0.95fr)_minmax(0,1.05fr)]">
      <section className="flex min-w-0 flex-col gap-4 rounded-[28px] border border-white/10 bg-slate-950/80 p-4 shadow-2xl shadow-black/20">
        <div className="flex flex-wrap items-center justify-between gap-3">
          <h2 className="text-lg font-semibold text-slate-50">Comparison Payload</h2>
          <div className="flex flex-wrap gap-2">
            <button
              className="rounded-full border border-white/10 px-4 py-2 text-sm text-slate-200 transition hover:border-orange-300/50"
              onClick={onReset}
              type="button"
            >
              Reset
            </button>
            <button
              className="rounded-full bg-linear-to-r from-orange-400 to-amber-300 px-4 py-2 text-sm font-semibold text-slate-950 transition hover:brightness-110"
              onClick={onRunCompare}
              type="button"
              disabled={busy}
            >
              Run Compare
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
                      onClick={() => onSelectCompareChange({ kind: "node", index })}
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
                      onClick={() => onSelectCompareChange({ kind: "edge", index })}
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
  );
}
