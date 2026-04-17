import type { DiagramModel } from "../../types";
import { EmptyState } from "../ui/EmptyState";

type DiagramOverviewComparisonProps = {
  base?: DiagramModel | null;
  left?: DiagramModel | null;
  right?: DiagramModel | null;
  result?: DiagramModel | null;
  resultLabel: string;
};

export function DiagramOverviewComparison({
  base,
  left,
  right,
  result,
  resultLabel,
}: DiagramOverviewComparisonProps) {
  if (!base && !left && !right && !result) {
    return (
      <EmptyState
        title="No diagram snapshot available"
        body="Edit the merge payload or run a merge action to inspect the source diagrams and the resulting output side by side."
      />
    );
  }

  return (
    <div className="grid gap-3 xl:grid-cols-4">
      <DiagramOverviewCard title="Base" diagram={base ?? null} tone="slate" />
      <DiagramOverviewCard title="Left" diagram={left ?? null} tone="amber" />
      <DiagramOverviewCard title="Right" diagram={right ?? null} tone="sky" />
      <DiagramOverviewCard title={resultLabel} diagram={result ?? null} tone="emerald" />
    </div>
  );
}

type DiagramOverviewCardProps = {
  title: string;
  diagram: DiagramModel | null;
  tone: "slate" | "amber" | "sky" | "emerald";
};

function DiagramOverviewCard({ title, diagram, tone }: DiagramOverviewCardProps) {
  const accentClass =
    tone === "amber"
      ? "border-amber-400/20 bg-amber-400/10"
      : tone === "sky"
        ? "border-sky-400/20 bg-sky-400/10"
        : tone === "emerald"
          ? "border-emerald-400/20 bg-emerald-400/10"
          : "border-white/8 bg-white/[0.03]";

  return (
    <section className={`rounded-[24px] border p-4 ${accentClass}`}>
      <div className="flex items-start justify-between gap-3">
        <div>
          <span className="block text-xs font-semibold uppercase tracking-[0.16em] text-slate-300">{title}</span>
          <strong className="mt-2 block text-sm text-slate-50">{diagram?.diagramId ?? "No diagram"}</strong>
          <p className="mt-1 text-xs text-slate-400">{diagram?.diagramType ?? "Unspecified type"}</p>
        </div>
        <div className="text-right">
          <div className="text-xs uppercase tracking-[0.14em] text-slate-400">Nodes</div>
          <strong className="text-lg text-slate-50">{diagram?.nodes.length ?? 0}</strong>
          <div className="mt-2 text-xs uppercase tracking-[0.14em] text-slate-400">Edges</div>
          <strong className="text-lg text-slate-50">{diagram?.edges.length ?? 0}</strong>
        </div>
      </div>

      <div className="mt-4 space-y-3">
        <EntityPreviewList
          title="Top nodes"
          values={(diagram?.nodes ?? []).slice(0, 4).map((node) => node.label ?? node.id)}
          emptyLabel="No nodes"
        />
        <EntityPreviewList
          title="Top edges"
          values={(diagram?.edges ?? []).slice(0, 4).map((edge) => edge.label ?? `${edge.sourceId} → ${edge.targetId}`)}
          emptyLabel="No edges"
        />
      </div>
    </section>
  );
}

type EntityPreviewListProps = {
  title: string;
  values: string[];
  emptyLabel: string;
};

function EntityPreviewList({ title, values, emptyLabel }: EntityPreviewListProps) {
  return (
    <div>
      <span className="block text-[11px] font-semibold uppercase tracking-[0.14em] text-slate-400">{title}</span>
      <div className="mt-2 space-y-2">
        {values.length > 0 ? (
          values.map((value, index) => (
            <div key={`${title}-${index}`} className="rounded-2xl border border-white/8 bg-slate-950/55 px-3 py-2 text-sm text-slate-200">
              {value}
            </div>
          ))
        ) : (
          <div className="rounded-2xl border border-dashed border-white/10 px-3 py-2 text-sm text-slate-500">
            {emptyLabel}
          </div>
        )}
      </div>
    </div>
  );
}
