import type { ConflictResolutionOption } from "../../types";

type OptionCardProps = {
  option: ConflictResolutionOption;
};

export function OptionCard({ option }: OptionCardProps) {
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
