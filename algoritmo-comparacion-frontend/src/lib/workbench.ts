import type {
  DiagramComparisonResult,
  DiagramEdge,
  DiagramMergeAnalysisResult,
  DiagramMergeResolutionResult,
  DiagramNode,
  EdgeMergeConflict,
  NodeMergeConflict,
} from "../types";

export type ConflictSelection =
  | { kind: "node"; index: number }
  | { kind: "edge"; index: number }
  | null;

export type CompareSelection =
  | { kind: "node"; index: number }
  | { kind: "edge"; index: number }
  | null;

export function collectMergeConflicts(
  analysis: DiagramMergeAnalysisResult | null,
  resolution: DiagramMergeResolutionResult | null,
): { nodes: NodeMergeConflict[]; edges: EdgeMergeConflict[] } {
  if (resolution) {
    return {
      nodes: resolution.remainingNodeConflicts,
      edges: resolution.remainingEdgeConflicts,
    };
  }

  return {
    nodes: analysis?.nodeConflicts ?? [],
    edges: analysis?.edgeConflicts ?? [],
  };
}

export function initialConflictSelection(result: DiagramMergeAnalysisResult | DiagramMergeResolutionResult): ConflictSelection {
  if ("nodeConflicts" in result && result.nodeConflicts.length > 0) {
    return { kind: "node", index: 0 };
  }

  if ("remainingNodeConflicts" in result && result.remainingNodeConflicts.length > 0) {
    return { kind: "node", index: 0 };
  }

  const edges = "edgeConflicts" in result ? result.edgeConflicts : result.remainingEdgeConflicts;
  return edges.length > 0 ? { kind: "edge", index: 0 } : null;
}

export function selectMergeConflict(
  conflicts: { nodes: NodeMergeConflict[]; edges: EdgeMergeConflict[] },
  selection: ConflictSelection,
): NodeMergeConflict | EdgeMergeConflict | null {
  if (!selection) {
    return conflicts.nodes[0] ?? conflicts.edges[0] ?? null;
  }

  return selection.kind === "node"
    ? conflicts.nodes[selection.index] ?? null
    : conflicts.edges[selection.index] ?? null;
}

export function collectCompareChanges(result: DiagramComparisonResult | null): {
  nodes: DiagramComparisonResult["modifiedNodes"];
  edges: DiagramComparisonResult["modifiedEdges"];
} {
  return {
    nodes: result?.modifiedNodes ?? [],
    edges: result?.modifiedEdges ?? [],
  };
}

export function initialCompareSelection(result: DiagramComparisonResult): CompareSelection {
  if (result.modifiedNodes.length > 0) {
    return { kind: "node", index: 0 };
  }

  return result.modifiedEdges.length > 0 ? { kind: "edge", index: 0 } : null;
}

export function selectCompareChange(
  changes: {
    nodes: DiagramComparisonResult["modifiedNodes"];
    edges: DiagramComparisonResult["modifiedEdges"];
  },
  selection: CompareSelection,
) {
  if (!selection) {
    return changes.nodes[0] ?? changes.edges[0] ?? null;
  }

  return selection.kind === "node"
    ? changes.nodes[selection.index] ?? null
    : changes.edges[selection.index] ?? null;
}

export function getCompareItemTitle(item: DiagramComparisonResult["modifiedNodes"][number] | DiagramComparisonResult["modifiedEdges"][number]) {
  return "sourceId" in item.right
    ? item.right.label ?? `${item.right.sourceId} → ${item.right.targetId}`
    : item.right.label ?? item.right.id;
}

export function buildHistoryMetrics(metrics: object) {
  return Object.entries(metrics)
    .filter(([, value]) => value !== null && value !== undefined)
    .slice(0, 4)
    .map(([key, value]) => ({
      label: humanizeMetricLabel(key),
      value: typeof value === "boolean" ? (value ? "Yes" : "No") : String(value),
    }));
}

export function prettyJson(value: string) {
  try {
    return JSON.stringify(JSON.parse(value) as unknown, null, 2);
  } catch {
    return value;
  }
}

export function buildEntityEntries(entity: DiagramNode | DiagramEdge): Array<[string, string]> {
  const baseEntries: Array<[string, string]> = [
    ["id", entity.id],
    ["type", entity.type],
  ];

  if ("sourceId" in entity) {
    baseEntries.push(["sourceId", entity.sourceId], ["targetId", entity.targetId]);
  }

  if (entity.label) {
    baseEntries.push(["label", entity.label]);
  }

  Object.entries(entity.properties).forEach(([key, value]) => {
    baseEntries.push([`properties.${key}`, value ?? "null"]);
  });

  return baseEntries;
}

export function isNodeConflict(conflict: NodeMergeConflict | EdgeMergeConflict): conflict is NodeMergeConflict {
  return "baseNode" in conflict;
}

function humanizeMetricLabel(value: string) {
  return value
    .replace(/([A-Z])/g, " $1")
    .replace(/^./, (letter) => letter.toUpperCase());
}
