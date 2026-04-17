type MetricProps = {
  label: string;
  value: string;
};

export function Metric({ label, value }: MetricProps) {
  return (
    <div className="rounded-[22px] border border-white/8 bg-white/[0.03] px-4 py-3">
      <span className="block text-xs uppercase tracking-[0.14em] text-slate-400">{label}</span>
      <strong className="text-xl text-slate-50">{value}</strong>
    </div>
  );
}
