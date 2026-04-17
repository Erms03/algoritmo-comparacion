import type { OperationHistoryEntry } from "../types";
import { buildHistoryMetrics, prettyJson } from "../lib/workbench";
import { EmptyState } from "../components/ui/EmptyState";
import { Metric } from "../components/ui/Metric";

type HistoryViewProps = {
  busy: boolean;
  selectedHistoryEntry: OperationHistoryEntry | null;
  onRefreshHistory: () => void;
};

export function HistoryView({ busy, selectedHistoryEntry, onRefreshHistory }: HistoryViewProps) {
  return (
    <div className="grid min-h-[calc(100vh-2rem)] grid-cols-1 gap-4">
      <section className="flex min-w-0 flex-col gap-4 rounded-[28px] border border-white/10 bg-slate-950/80 p-4 shadow-2xl shadow-black/20">
        <div className="flex items-center justify-between gap-3">
          <h2 className="text-lg font-semibold text-slate-50">History Detail</h2>
          <button
            className="rounded-full border border-white/10 px-4 py-2 text-sm text-slate-200 transition hover:border-orange-300/50"
            onClick={onRefreshHistory}
            disabled={busy}
          >
            Refresh Timeline
          </button>
        </div>

        {selectedHistoryEntry ? (
          <div className="grid gap-4">
            <div className="rounded-[24px] border border-white/10 bg-white/[0.03] p-4">
              <span className="mb-2 inline-flex rounded-full bg-white/8 px-2.5 py-1 text-[11px] uppercase tracking-[0.16em] text-orange-100">
                {selectedHistoryEntry.operationType}
              </span>
              <strong className="block text-slate-50">{new Date(selectedHistoryEntry.createdAtUtc).toLocaleString()}</strong>
              <p className="mt-2 text-sm text-slate-400">{selectedHistoryEntry.summary}</p>
            </div>

            <div className="grid grid-cols-2 gap-3 xl:grid-cols-4">
              {buildHistoryMetrics(selectedHistoryEntry.metrics ?? {}).map((item) => (
                <Metric key={item.label} label={item.label} value={item.value} />
              ))}
            </div>

            <div className="grid gap-4 xl:grid-cols-2">
              <section className="min-w-0 rounded-[24px] border border-white/10 bg-slate-950/90 p-4">
                <h3 className="mb-3 text-sm font-semibold uppercase tracking-[0.16em] text-slate-300">Request</h3>
                <pre className="overflow-auto text-sm text-slate-200">{prettyJson(selectedHistoryEntry.requestJson)}</pre>
              </section>
              <section className="min-w-0 rounded-[24px] border border-white/10 bg-slate-950/90 p-4">
                <h3 className="mb-3 text-sm font-semibold uppercase tracking-[0.16em] text-slate-300">Response</h3>
                <pre className="overflow-auto text-sm text-slate-200">{prettyJson(selectedHistoryEntry.responseJson)}</pre>
              </section>
            </div>
          </div>
        ) : (
          <EmptyState
            title="No history item selected"
            body="Choose an operation from the timeline to inspect the stored request and response."
          />
        )}
      </section>
    </div>
  );
}
