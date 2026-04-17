import type { DiagramEdge, DiagramNode } from "../../types";
import { buildEntityEntries } from "../../lib/workbench";

type EntitySnapshotProps = {
  title: string;
  entity: DiagramNode | DiagramEdge | null;
};

export function EntitySnapshot({ title, entity }: EntitySnapshotProps) {
  if (!entity) {
    return (
      <div className="rounded-[20px] border border-dashed border-white/10 bg-white/[0.02] p-4">
        <h4 className="text-sm font-semibold uppercase tracking-[0.16em] text-slate-300">{title}</h4>
        <p className="mt-3 text-sm text-slate-500">No entity available.</p>
      </div>
    );
  }

  const entries = buildEntityEntries(entity);

  return (
    <div className="rounded-[20px] border border-white/10 bg-slate-950/80 p-4">
      <h4 className="text-sm font-semibold uppercase tracking-[0.16em] text-slate-300">{title}</h4>
      <div className="mt-3 space-y-2">
        {entries.map(([key, value]) => (
          <div key={key} className="rounded-2xl border border-white/6 bg-white/[0.03] px-3 py-2">
            <span className="block text-[11px] uppercase tracking-[0.14em] text-slate-500">{key}</span>
            <strong className="break-all text-sm font-medium text-slate-100">{value}</strong>
          </div>
        ))}
      </div>
    </div>
  );
}
