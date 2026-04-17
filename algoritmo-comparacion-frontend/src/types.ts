export type ViewMode = "compare" | "merge" | "history";

export type MatchType = "ExactId" | "Semantic";

export type OperationHistoryType =
  | "Compare"
  | "CompareRaw"
  | "MergeAnalyze"
  | "MergeAnalyzeRaw"
  | "MergeResolve"
  | "MergeResolveRecommended"
  | "MergeResolveRaw"
  | "MergeResolveRawRecommended";

export interface DiagramNode {
  id: string;
  type: string;
  label?: string | null;
  properties: Record<string, string | null>;
}

export interface DiagramEdge {
  id: string;
  sourceId: string;
  targetId: string;
  type: string;
  label?: string | null;
  properties: Record<string, string | null>;
}

export interface PropertyChange {
  propertyName: string;
  leftValue?: string | null;
  rightValue?: string | null;
}

export interface MatchedNode {
  matchKey: string;
  matchType: MatchType;
  score: number;
  left: DiagramNode;
  right: DiagramNode;
}

export interface ModifiedNode {
  matchKey: string;
  matchType: MatchType;
  score: number;
  left: DiagramNode;
  right: DiagramNode;
  changes: PropertyChange[];
}

export interface MatchedEdge {
  matchKey: string;
  matchType: MatchType;
  score: number;
  left: DiagramEdge;
  right: DiagramEdge;
}

export interface ModifiedEdge {
  matchKey: string;
  matchType: MatchType;
  score: number;
  left: DiagramEdge;
  right: DiagramEdge;
  changes: PropertyChange[];
}

export interface DiagramComparisonResult {
  matchedNodes: MatchedNode[];
  addedNodes: DiagramNode[];
  removedNodes: DiagramNode[];
  modifiedNodes: ModifiedNode[];
  matchedEdges: MatchedEdge[];
  addedEdges: DiagramEdge[];
  removedEdges: DiagramEdge[];
  modifiedEdges: ModifiedEdge[];
  similarityScore: number;
}

export interface ConflictResolutionOption {
  strategy: "KeepBase" | "KeepLeft" | "KeepRight" | "Delete";
  description: string;
  isRecommended: boolean;
}

export type MergeResolutionStrategy = ConflictResolutionOption["strategy"];

export interface ConflictResolutionChoiceDraft {
  elementKey: string;
  strategy: MergeResolutionStrategy;
  propertyName?: string | null;
}

export interface NodeMergeConflict {
  elementKey: string;
  reason: string;
  baseNode?: DiagramNode | null;
  leftNode?: DiagramNode | null;
  rightNode?: DiagramNode | null;
  differences: PropertyChange[];
  options: ConflictResolutionOption[];
}

export interface EdgeMergeConflict {
  elementKey: string;
  reason: string;
  baseEdge?: DiagramEdge | null;
  leftEdge?: DiagramEdge | null;
  rightEdge?: DiagramEdge | null;
  differences: PropertyChange[];
  options: ConflictResolutionOption[];
}

export interface DiagramMergeAnalysisResult {
  mergedDiagram: {
    diagramId?: string | null;
    diagramType?: string | null;
    nodes: DiagramNode[];
    edges: DiagramEdge[];
  };
  nodeConflicts: NodeMergeConflict[];
  edgeConflicts: EdgeMergeConflict[];
  hasConflicts: boolean;
}

export interface AppliedConflictResolution {
  elementKey: string;
  strategy: "KeepBase" | "KeepLeft" | "KeepRight" | "Delete";
  propertyName?: string | null;
}

export interface DiagramMergeResolutionResult {
  resolvedDiagram: {
    diagramId?: string | null;
    diagramType?: string | null;
    nodes: DiagramNode[];
    edges: DiagramEdge[];
  };
  appliedNodeResolutions: AppliedConflictResolution[];
  appliedEdgeResolutions: AppliedConflictResolution[];
  remainingNodeConflicts: NodeMergeConflict[];
  remainingEdgeConflicts: EdgeMergeConflict[];
  isFullyResolved: boolean;
}

export interface OperationHistoryMetrics {
  similarityScore?: number | null;
  addedNodes?: number | null;
  removedNodes?: number | null;
  modifiedNodes?: number | null;
  addedEdges?: number | null;
  removedEdges?: number | null;
  modifiedEdges?: number | null;
  hasConflicts?: boolean | null;
  isFullyResolved?: boolean | null;
  nodeConflicts?: number | null;
  edgeConflicts?: number | null;
  appliedNodeResolutions?: number | null;
  appliedEdgeResolutions?: number | null;
}

export interface OperationHistorySummary {
  id: string;
  operationType: OperationHistoryType;
  createdAtUtc: string;
  summary: string;
  metrics: OperationHistoryMetrics;
}

export interface OperationHistoryEntry extends OperationHistorySummary {
  requestJson: string;
  responseJson: string;
}
