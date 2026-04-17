import type { DiagramEdge, DiagramNode, PropertyChange } from "../../types";
import { EntitySnapshot } from "./EntitySnapshot";
import { PropertyDiffRow } from "./PropertyDiffRow";

type DiffInspectorProps = {
  title: string;
  subtitle: string;
  left: DiagramNode | DiagramEdge;
  right: DiagramNode | DiagramEdge;
  changes: PropertyChange[];
};

export function DiffInspector({ title, subtitle, left, right, changes }: DiffInspectorProps) {
  return (
    <div className="grid gap-4">
      <div>
        <h3 className="text-lg font-semibold text-slate-50">{title}</h3>
        <p className="text-sm text-slate-400">{subtitle}</p>
      </div>

      <div className="grid gap-4 xl:grid-cols-2">
        <EntitySnapshot title="Previous" entity={left} />
        <EntitySnapshot title="Current" entity={right} />
      </div>

      <div className="rounded-[20px] border border-white/10 bg-slate-950/80 p-4">
        <h4 className="text-sm font-semibold uppercase tracking-[0.16em] text-slate-300">Changed fields</h4>
        <div className="mt-3 space-y-3">
          {changes.map((change) => (
            <PropertyDiffRow key={change.propertyName} change={change} />
          ))}
        </div>
      </div>
    </div>
  );
}
