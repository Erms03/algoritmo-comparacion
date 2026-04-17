import type { ReactNode } from "react";

type ChangeListSectionProps = {
  title: string;
  count: number;
  children: ReactNode;
};

export function ChangeListSection({ title, count, children }: ChangeListSectionProps) {
  return (
    <section className="space-y-2">
      <div className="flex items-center justify-between">
        <h3 className="text-xs font-semibold uppercase tracking-[0.16em] text-slate-400">{title}</h3>
        <span className="rounded-full bg-white/6 px-2 py-1 text-[11px] text-slate-300">{count}</span>
      </div>
      {count > 0 ? children : <p className="text-sm text-slate-500">Nothing to show.</p>}
    </section>
  );
}
