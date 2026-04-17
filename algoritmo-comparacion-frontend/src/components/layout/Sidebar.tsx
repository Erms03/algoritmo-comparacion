import type { FormEventHandler } from "react";
import type { UseFormRegisterReturn } from "react-hook-form";
import type { OperationHistorySummary, ViewMode } from "../../types";
import { EmptyState } from "../ui/EmptyState";
import { NavButton } from "../ui/NavButton";

type SidebarProps = {
  view: ViewMode;
  onViewChange: (view: ViewMode) => void;
  heroSummary: string;
  status: string;
  error: string | null;
  busy: boolean;
  historyItems: OperationHistorySummary[];
  selectedHistoryId: string | null;
  onSelectHistory: (id: string) => void;
  onRefreshHistory: () => void;
  historyFilterField: UseFormRegisterReturn<"operationType">;
  onSubmitHistoryFilter: FormEventHandler<HTMLFormElement>;
};

export function Sidebar({
  view,
  onViewChange,
  heroSummary,
  status,
  error,
  busy,
  historyItems,
  selectedHistoryId,
  onSelectHistory,
  onRefreshHistory,
  historyFilterField,
  onSubmitHistoryFilter,
}: SidebarProps) {
  return (
    <aside className="border-b border-white/10 bg-slate-950/70 p-4 backdrop-blur xl:border-r xl:border-b-0">
      <div className="space-y-4">
        <section className="rounded-[28px] border border-white/10 bg-slate-950/60 p-5 shadow-2xl shadow-black/20">
          <p className="mb-2 text-xs font-semibold uppercase tracking-[0.24em] text-orange-300">Diagram Version Desk</p>
          <h1 className="text-3xl font-semibold leading-none text-slate-50">Versionado semantico para diagramas</h1>
          <p className="mt-4 text-sm text-slate-400">{heroSummary}</p>
        </section>

        <nav className="grid gap-2 rounded-[28px] border border-white/10 bg-slate-950/60 p-3 shadow-2xl shadow-black/20">
          <NavButton active={view === "compare"} onClick={() => onViewChange("compare")}>
            Compare
          </NavButton>
          <NavButton active={view === "merge"} onClick={() => onViewChange("merge")}>
            Merge
          </NavButton>
          <NavButton active={view === "history"} onClick={() => onViewChange("history")}>
            History
          </NavButton>
        </nav>

        <section className="flex items-start gap-3 rounded-[28px] border border-white/10 bg-slate-950/60 p-4 shadow-2xl shadow-black/20">
          <span className={`mt-1 h-3 w-3 rounded-full ${busy ? "bg-emerald-300 shadow-[0_0_0_8px_rgba(110,231,183,0.12)]" : "bg-white/20"}`} />
          <div>
            <strong className="text-sm text-slate-50">{status}</strong>
            <p className="mt-1 text-sm text-slate-400">{error ?? "Backend connected to compare, merge, and inspect operation history."}</p>
          </div>
        </section>

        <section className="flex min-h-[320px] flex-col gap-3 rounded-[28px] border border-white/10 bg-slate-950/60 p-4 shadow-2xl shadow-black/20">
          <div className="flex items-center justify-between gap-3">
            <h2 className="text-sm font-semibold uppercase tracking-[0.16em] text-slate-300">Timeline</h2>
            <button
              className="rounded-full border border-white/10 px-4 py-2 text-sm text-slate-200 transition hover:border-orange-300/50 hover:text-white"
              onClick={onRefreshHistory}
              disabled={busy}
            >
              Refresh
            </button>
          </div>

          <form className="space-y-2" onSubmit={onSubmitHistoryFilter}>
            <input
              {...historyFilterField}
              className="w-full rounded-2xl border border-white/10 bg-slate-950/80 px-4 py-3 text-sm text-slate-100 outline-none ring-0 placeholder:text-slate-500 focus:border-orange-300/40"
              placeholder="Filter by operation type"
            />
            <button className="w-full rounded-full bg-white/5 px-4 py-2 text-sm text-slate-200 transition hover:border-orange-300/50 hover:bg-white/10" type="submit">
              Apply Filter
            </button>
          </form>

          <div className="grid gap-3 overflow-auto pr-1">
            {historyItems.map((item) => (
              <button
                key={item.id}
                className={`rounded-3xl border px-4 py-4 text-left transition ${
                  selectedHistoryId === item.id
                    ? "border-orange-300/40 bg-orange-400/10"
                    : "border-white/8 bg-white/[0.03] hover:border-orange-300/30 hover:bg-white/[0.06]"
                }`}
                onClick={() => onSelectHistory(item.id)}
              >
                <span className="mb-2 inline-flex rounded-full bg-white/8 px-2.5 py-1 text-[11px] uppercase tracking-[0.16em] text-orange-100">
                  {item.operationType}
                </span>
                <strong className="block text-sm text-slate-50">{new Date(item.createdAtUtc).toLocaleString()}</strong>
                <p className="mt-2 text-sm text-slate-400">{item.summary}</p>
              </button>
            ))}

            {historyItems.length === 0 && (
              <EmptyState title="No timeline entries yet" body="Run a compare or merge action to populate the operation history." />
            )}
          </div>
        </section>
      </div>
    </aside>
  );
}
