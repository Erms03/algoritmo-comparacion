import { useEffect, useMemo, useState } from "react";
import { analyzeMerge, compare, getHistoryEntry, listHistory, resolveMerge, resolveMergeRecommended } from "./api";
import type {
  DiagramComparisonResult,
  DiagramMergeAnalysisResult,
  DiagramMergeResolutionResult,
  OperationHistoryEntry,
  OperationHistorySummary,
  ViewMode,
} from "./types";

const compareSeed = `{
  "left": {
    "diagramId": "v1",
    "nodes": [
      { "id": "api", "type": "service", "label": "API" }
    ],
    "edges": []
  },
  "right": {
    "diagramId": "v2",
    "nodes": [
      { "id": "api", "type": "service", "label": "API Gateway" }
    ],
    "edges": []
  }
}`;

const mergeSeed = `{
  "base": {
    "diagramId": "base",
    "nodes": [
      {
        "id": "api",
        "type": "service",
        "label": "API",
        "properties": { "protocol": "http" }
      }
    ],
    "edges": []
  },
  "left": {
    "diagramId": "left",
    "nodes": [
      {
        "id": "api",
        "type": "service",
        "label": "API Gateway",
        "properties": { "protocol": "grpc" }
      }
    ],
    "edges": []
  },
  "right": {
    "diagramId": "right",
    "nodes": [
      {
        "id": "api",
        "type": "service",
        "label": "Public API",
        "properties": { "protocol": "https" }
      }
    ],
    "edges": []
  },
  "nodeChoices": [
    {
      "elementKey": "node:id:api",
      "propertyName": "label",
      "strategy": "KeepLeft"
    },
    {
      "elementKey": "node:id:api",
      "propertyName": "properties.protocol",
      "strategy": "KeepRight"
    }
  ],
  "edgeChoices": []
}`;

function App() {
  const [view, setView] = useState<ViewMode>("compare");
  const [compareInput, setCompareInput] = useState(compareSeed);
  const [mergeInput, setMergeInput] = useState(mergeSeed);
  const [compareResult, setCompareResult] = useState<DiagramComparisonResult | null>(null);
  const [mergeAnalysisResult, setMergeAnalysisResult] = useState<DiagramMergeAnalysisResult | null>(null);
  const [mergeResolutionResult, setMergeResolutionResult] = useState<DiagramMergeResolutionResult | null>(null);
  const [historyItems, setHistoryItems] = useState<OperationHistorySummary[]>([]);
  const [selectedHistoryId, setSelectedHistoryId] = useState<string | null>(null);
  const [selectedHistoryEntry, setSelectedHistoryEntry] = useState<OperationHistoryEntry | null>(null);
  const [historyFilter, setHistoryFilter] = useState("");
  const [status, setStatus] = useState("Ready");
  const [error, setError] = useState<string | null>(null);
  const [busy, setBusy] = useState(false);

  useEffect(() => {
    void refreshHistory();
  }, []);

  useEffect(() => {
    if (!selectedHistoryId) {
      setSelectedHistoryEntry(null);
      return;
    }

    void (async () => {
      try {
        const entry = await getHistoryEntry(selectedHistoryId);
        setSelectedHistoryEntry(entry);
      } catch (reason) {
        setError(reason instanceof Error ? reason.message : "Failed to load history entry.");
      }
    })();
  }, [selectedHistoryId]);

  const heroSummary = useMemo(() => {
    if (compareResult) {
      return `Similarity ${(compareResult.similarityScore * 100).toFixed(0)}% with ${compareResult.modifiedNodes.length} modified nodes.`;
    }

    if (mergeResolutionResult) {
      return mergeResolutionResult.isFullyResolved
        ? `Merge resolved with ${mergeResolutionResult.appliedNodeResolutions.length + mergeResolutionResult.appliedEdgeResolutions.length} decisions.`
        : `Merge still has ${mergeResolutionResult.remainingNodeConflicts.length + mergeResolutionResult.remainingEdgeConflicts.length} pending conflicts.`;
    }

    if (mergeAnalysisResult) {
      return mergeAnalysisResult.hasConflicts
        ? `Merge analysis found ${mergeAnalysisResult.nodeConflicts.length + mergeAnalysisResult.edgeConflicts.length} conflicts.`
        : "Merge analysis can be applied without conflicts.";
    }

    return "Open a payload, inspect changes, and keep the timeline under control.";
  }, [compareResult, mergeAnalysisResult, mergeResolutionResult]);

  async function handleCompare() {
    await run("Running semantic comparison...", async () => {
      const payload = JSON.parse(compareInput) as unknown;
      const result = await compare(payload);
      setCompareResult(result);
      setMergeAnalysisResult(null);
      setMergeResolutionResult(null);
      setView("compare");
      await refreshHistory();
    });
  }

  async function handleAnalyzeMerge() {
    await run("Analyzing merge conflict graph...", async () => {
      const payload = JSON.parse(mergeInput) as unknown;
      const result = await analyzeMerge(payload);
      setMergeAnalysisResult(result);
      setMergeResolutionResult(null);
      setView("merge");
      await refreshHistory();
    });
  }

  async function handleResolveMerge() {
    await run("Applying chosen merge strategies...", async () => {
      const payload = JSON.parse(mergeInput) as unknown;
      const result = await resolveMerge(payload);
      setMergeResolutionResult(result);
      setMergeAnalysisResult(null);
      setView("merge");
      await refreshHistory();
    });
  }

  async function handleResolveRecommended() {
    await run("Applying recommended resolution plan...", async () => {
      const payload = JSON.parse(mergeInput) as unknown;
      const result = await resolveMergeRecommended(payload);
      setMergeResolutionResult(result);
      setMergeAnalysisResult(null);
      setView("merge");
      await refreshHistory();
    });
  }

  async function refreshHistory() {
    await run("Refreshing operation timeline...", async () => {
      const items = await listHistory(historyFilter || undefined);
      setHistoryItems(items);
      if (items.length > 0 && !selectedHistoryId) {
        setSelectedHistoryId(items[0].id);
      }
    }, false);
  }

  async function run(message: string, action: () => Promise<void>, clearError = true) {
    setBusy(true);
    setStatus(message);
    if (clearError) {
      setError(null);
    }

    try {
      await action();
      setStatus("Completed");
    } catch (reason) {
      setError(reason instanceof Error ? reason.message : "Unexpected error");
      setStatus("Failed");
    } finally {
      setBusy(false);
    }
  }

  return (
    <div className="shell">
      <aside className="sidebar">
        <div className="brand-block">
          <p className="eyebrow">Diagram Version Desk</p>
          <h1>Versionado semantico para diagramas</h1>
          <p className="brand-copy">{heroSummary}</p>
        </div>

        <nav className="nav-panel">
          <button className={view === "compare" ? "nav-item active" : "nav-item"} onClick={() => setView("compare")}>
            Compare
          </button>
          <button className={view === "merge" ? "nav-item active" : "nav-item"} onClick={() => setView("merge")}>
            Merge
          </button>
          <button className={view === "history" ? "nav-item active" : "nav-item"} onClick={() => setView("history")}>
            History
          </button>
        </nav>

        <section className="status-card">
          <span className={busy ? "pulse-dot active" : "pulse-dot"} />
          <div>
            <strong>{status}</strong>
            <p>{error ?? "Backend connected to compare, merge, and inspect operation history."}</p>
          </div>
        </section>

        <section className="history-card">
          <div className="section-head">
            <h2>Timeline</h2>
            <button onClick={() => void refreshHistory()} disabled={busy}>
              Refresh
            </button>
          </div>

          <input
            className="filter-input"
            placeholder="Filter by operation type"
            value={historyFilter}
            onChange={(event) => setHistoryFilter(event.target.value)}
          />

          <div className="timeline-list">
            {historyItems.map((item) => (
              <button
                key={item.id}
                className={selectedHistoryId === item.id ? "timeline-item selected" : "timeline-item"}
                onClick={() => {
                  setSelectedHistoryId(item.id);
                  setView("history");
                }}
              >
                <span className="timeline-type">{item.operationType}</span>
                <strong>{new Date(item.createdAtUtc).toLocaleString()}</strong>
                <p>{item.summary}</p>
              </button>
            ))}
          </div>
        </section>
      </aside>

      <main className="workspace">
        {view === "compare" && (
          <section className="panel-grid">
            <section className="editor-panel">
              <div className="section-head">
                <h2>Comparison Payload</h2>
                <div className="actions">
                  <button onClick={() => setCompareInput(compareSeed)}>Reset</button>
                  <button className="accent" onClick={() => void handleCompare()} disabled={busy}>
                    Run Compare
                  </button>
                </div>
              </div>
              <textarea value={compareInput} onChange={(event) => setCompareInput(event.target.value)} spellCheck={false} />
            </section>

            <section className="result-panel">
              <div className="section-head">
                <h2>Inspection</h2>
              </div>

              {compareResult ? (
                <>
                  <div className="metric-strip">
                    <Metric label="Similarity" value={`${(compareResult.similarityScore * 100).toFixed(0)}%`} />
                    <Metric label="Modified Nodes" value={String(compareResult.modifiedNodes.length)} />
                    <Metric label="Added Nodes" value={String(compareResult.addedNodes.length)} />
                    <Metric label="Removed Nodes" value={String(compareResult.removedNodes.length)} />
                  </div>

                  <pre>{JSON.stringify(compareResult, null, 2)}</pre>
                </>
              ) : (
                <EmptyState title="No comparison executed yet" body="Run a compare request to inspect semantic matches, differences, and similarity score." />
              )}
            </section>
          </section>
        )}

        {view === "merge" && (
          <section className="panel-grid">
            <section className="editor-panel">
              <div className="section-head">
                <h2>Merge Payload</h2>
                <div className="actions cluster">
                  <button onClick={() => setMergeInput(mergeSeed)}>Reset</button>
                  <button onClick={() => void handleAnalyzeMerge()} disabled={busy}>
                    Analyze
                  </button>
                  <button onClick={() => void handleResolveRecommended()} disabled={busy}>
                    Resolve Recommended
                  </button>
                  <button className="accent" onClick={() => void handleResolveMerge()} disabled={busy}>
                    Resolve Manual
                  </button>
                </div>
              </div>
              <textarea value={mergeInput} onChange={(event) => setMergeInput(event.target.value)} spellCheck={false} />
            </section>

            <section className="result-panel">
              <div className="section-head">
                <h2>Merge Console</h2>
              </div>

              {mergeResolutionResult ? (
                <>
                  <div className="metric-strip">
                    <Metric label="Resolved" value={mergeResolutionResult.isFullyResolved ? "Yes" : "Partial"} />
                    <Metric label="Applied" value={String(mergeResolutionResult.appliedNodeResolutions.length + mergeResolutionResult.appliedEdgeResolutions.length)} />
                    <Metric label="Pending" value={String(mergeResolutionResult.remainingNodeConflicts.length + mergeResolutionResult.remainingEdgeConflicts.length)} />
                  </div>
                  <pre>{JSON.stringify(mergeResolutionResult, null, 2)}</pre>
                </>
              ) : mergeAnalysisResult ? (
                <>
                  <div className="metric-strip">
                    <Metric label="Conflicts" value={String(mergeAnalysisResult.nodeConflicts.length + mergeAnalysisResult.edgeConflicts.length)} />
                    <Metric label="Nodes" value={String(mergeAnalysisResult.nodeConflicts.length)} />
                    <Metric label="Edges" value={String(mergeAnalysisResult.edgeConflicts.length)} />
                  </div>
                  <pre>{JSON.stringify(mergeAnalysisResult, null, 2)}</pre>
                </>
              ) : (
                <EmptyState title="No merge action executed yet" body="Analyze or resolve a merge payload to inspect conflicts and applied decisions." />
              )}
            </section>
          </section>
        )}

        {view === "history" && (
          <section className="panel-grid single">
            <section className="history-detail-panel">
              <div className="section-head">
                <h2>History Detail</h2>
                <button onClick={() => void refreshHistory()} disabled={busy}>
                  Refresh Timeline
                </button>
              </div>

              {selectedHistoryEntry ? (
                <div className="history-detail">
                  <div className="history-hero">
                    <span className="timeline-type">{selectedHistoryEntry.operationType}</span>
                    <strong>{new Date(selectedHistoryEntry.createdAtUtc).toLocaleString()}</strong>
                    <p>{selectedHistoryEntry.summary}</p>
                  </div>

                  <div className="history-columns">
                    <div>
                      <h3>Request</h3>
                      <pre>{selectedHistoryEntry.requestJson}</pre>
                    </div>
                    <div>
                      <h3>Response</h3>
                      <pre>{selectedHistoryEntry.responseJson}</pre>
                    </div>
                  </div>
                </div>
              ) : (
                <EmptyState title="No history item selected" body="Choose an operation from the timeline to inspect the stored request and response." />
              )}
            </section>
          </section>
        )}
      </main>
    </div>
  );
}

function Metric({ label, value }: { label: string; value: string }) {
  return (
    <div className="metric-card">
      <span>{label}</span>
      <strong>{value}</strong>
    </div>
  );
}

function EmptyState({ title, body }: { title: string; body: string }) {
  return (
    <div className="empty-state">
      <h3>{title}</h3>
      <p>{body}</p>
    </div>
  );
}

export default App;
