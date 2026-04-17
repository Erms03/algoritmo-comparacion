import type { ConflictResolutionChoiceDraft, EdgeMergeConflict, MergeResolutionStrategy, NodeMergeConflict } from "../../types";
import { getSelectedStrategy } from "../../lib/mergeResolution";
import { isNodeConflict } from "../../lib/workbench";
import { EntitySnapshot } from "./EntitySnapshot";
import { OptionCard } from "./OptionCard";
import { PropertyDiffRow } from "./PropertyDiffRow";
import { ResolutionStrategySelector } from "./ResolutionStrategySelector";

type ConflictInspectorProps = {
  conflict: NodeMergeConflict | EdgeMergeConflict;
  selectedChoices: ConflictResolutionChoiceDraft[];
  onSelectPropertyStrategy: (elementKey: string, propertyName: string, strategy: MergeResolutionStrategy) => void;
  onSelectElementStrategy: (elementKey: string, strategy: MergeResolutionStrategy) => void;
};

export function ConflictInspector({
  conflict,
  selectedChoices,
  onSelectPropertyStrategy,
  onSelectElementStrategy,
}: ConflictInspectorProps) {
  const leftEntity = isNodeConflict(conflict) ? conflict.leftNode : conflict.leftEdge;
  const rightEntity = isNodeConflict(conflict) ? conflict.rightNode : conflict.rightEdge;
  const baseEntity = isNodeConflict(conflict) ? conflict.baseNode : conflict.baseEdge;
  const selectedElementStrategy = getSelectedStrategy(selectedChoices, conflict.elementKey);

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
            <PropertyDiffRow
              key={change.propertyName}
              change={change}
              actions={
                <ResolutionStrategySelector
                  options={conflict.options}
                  selectedStrategy={getSelectedStrategy(selectedChoices, conflict.elementKey, change.propertyName)}
                  onSelectStrategy={(strategy) =>
                    onSelectPropertyStrategy(conflict.elementKey, change.propertyName, strategy)
                  }
                  compact
                />
              }
            />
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
        <div className="mt-4 rounded-2xl border border-white/8 bg-white/[0.03] p-3">
          <span className="block text-[11px] uppercase tracking-[0.14em] text-slate-500">Whole element</span>
          <ResolutionStrategySelector
            options={conflict.options}
            selectedStrategy={selectedElementStrategy}
            onSelectStrategy={(strategy) => onSelectElementStrategy(conflict.elementKey, strategy)}
          />
        </div>
      </div>
    </div>
  );
}
