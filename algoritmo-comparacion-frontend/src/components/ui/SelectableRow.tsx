type SelectableRowProps = {
  active: boolean;
  onClick: () => void;
  title: string;
  subtitle: string;
  badge: string;
};

export function SelectableRow({ active, onClick, title, subtitle, badge }: SelectableRowProps) {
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
