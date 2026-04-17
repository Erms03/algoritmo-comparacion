import type { ConflictResolutionOption, MergeResolutionStrategy } from "../../types";

type ResolutionStrategySelectorProps = {
  options: ConflictResolutionOption[];
  selectedStrategy: MergeResolutionStrategy | null;
  onSelectStrategy: (strategy: MergeResolutionStrategy) => void;
  compact?: boolean;
};

export function ResolutionStrategySelector({
  options,
  selectedStrategy,
  onSelectStrategy,
  compact = false,
}: ResolutionStrategySelectorProps) {
  return (
    <div className={`flex flex-wrap gap-2 ${compact ? "" : "pt-1"}`}>
      {options.map((option) => {
        const isSelected = selectedStrategy === option.strategy;

        return (
          <button
            key={option.strategy}
            className={`rounded-full border px-3 py-1.5 text-xs font-semibold uppercase tracking-[0.14em] transition ${
              isSelected
                ? "border-orange-300/50 bg-orange-400/15 text-orange-100"
                : "border-white/10 bg-white/[0.04] text-slate-300 hover:border-orange-300/30 hover:text-white"
            }`}
            onClick={() => onSelectStrategy(option.strategy)}
            type="button"
          >
            {option.strategy}
            {option.isRecommended ? " *" : ""}
          </button>
        );
      })}
    </div>
  );
}
