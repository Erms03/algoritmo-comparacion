type SimpleEntityRowProps = {
  title: string;
  subtitle: string;
  tone: "green" | "rose" | "emerald";
};

export function SimpleEntityRow({ title, subtitle, tone }: SimpleEntityRowProps) {
  const toneClass =
    tone === "green"
      ? "border-emerald-400/20 bg-emerald-400/10 text-emerald-100"
      : tone === "emerald"
        ? "border-teal-400/20 bg-teal-400/10 text-teal-100"
        : "border-rose-400/20 bg-rose-400/10 text-rose-100";

  return (
    <div className={`rounded-2xl border px-3 py-3 ${toneClass}`}>
      <strong className="block text-sm">{title}</strong>
      <p className="mt-1 text-xs opacity-80">{subtitle}</p>
    </div>
  );
}
