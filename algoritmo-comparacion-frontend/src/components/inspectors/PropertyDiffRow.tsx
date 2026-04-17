import type { PropertyChange } from "../../types";
import type { ReactNode } from "react";

type ValuePillProps = {
  label: string;
  value: string | null | undefined;
  tone: "amber" | "sky";
};

type PropertyDiffRowProps = {
  change: PropertyChange;
  actions?: ReactNode;
};

function ValuePill({ label, value, tone }: ValuePillProps) {
  const toneClass = tone === "amber" ? "border-amber-400/20 bg-amber-400/10" : "border-sky-400/20 bg-sky-400/10";

  return (
    <div className={`rounded-2xl border px-3 py-2 ${toneClass}`}>
      <span className="block text-[11px] uppercase tracking-[0.14em] text-slate-400">{label}</span>
      <strong className="break-all text-sm text-slate-100">{value ?? "null"}</strong>
    </div>
  );
}

export function PropertyDiffRow({ change, actions }: PropertyDiffRowProps) {
  return (
    <div className="rounded-2xl border border-white/8 bg-white/[0.03] p-3">
      <div className="grid gap-2 lg:grid-cols-[180px_minmax(0,1fr)_minmax(0,1fr)]">
      <div className="text-xs font-semibold uppercase tracking-[0.16em] text-slate-400">{change.propertyName}</div>
      <ValuePill label="Left" value={change.leftValue} tone="amber" />
      <ValuePill label="Right" value={change.rightValue} tone="sky" />
      </div>
      {actions ? <div className="mt-3">{actions}</div> : null}
    </div>
  );
}
