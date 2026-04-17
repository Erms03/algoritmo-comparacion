import { useMemo, useState } from "react";
import { useMutation, useQueryClient } from "@tanstack/react-query";
import { useForm } from "react-hook-form";
import { analyzeMerge, resolveMerge, resolveMergeRecommended } from "../api";
import { mergeSeed } from "../constants/seeds";
import { buildManualResolvePayload, extractMergeSourceDiagrams, upsertResolutionChoice } from "../lib/mergeResolution";
import {
  collectMergeConflicts,
  initialConflictSelection,
  selectMergeConflict,
  type ConflictSelection,
} from "../lib/workbench";
import type {
  ConflictResolutionChoiceDraft,
  DiagramMergeAnalysisResult,
  DiagramMergeResolutionResult,
  MergeResolutionStrategy,
} from "../types";

type JsonFormValues = {
  payload: string;
};

type UseMergeWorkbenchOptions = {
  onAnalyzeStart: () => void;
  onResolveStart: () => void;
  onRecommendedStart: () => void;
  onAnalyzeSuccess: () => void;
  onResolveSuccess: () => void;
  onRecommendedSuccess: () => void;
  onError: (reason: unknown) => void;
};

export function useMergeWorkbench({
  onAnalyzeStart,
  onResolveStart,
  onRecommendedStart,
  onAnalyzeSuccess,
  onResolveSuccess,
  onRecommendedSuccess,
  onError,
}: UseMergeWorkbenchOptions) {
  const queryClient = useQueryClient();
  const [mergeAnalysisResult, setMergeAnalysisResult] = useState<DiagramMergeAnalysisResult | null>(null);
  const [mergeResolutionResult, setMergeResolutionResult] = useState<DiagramMergeResolutionResult | null>(null);
  const [selectedConflict, setSelectedConflict] = useState<ConflictSelection>(null);
  const [nodeResolutionChoices, setNodeResolutionChoices] = useState<ConflictResolutionChoiceDraft[]>([]);
  const [edgeResolutionChoices, setEdgeResolutionChoices] = useState<ConflictResolutionChoiceDraft[]>([]);

  const mergeForm = useForm<JsonFormValues>({
    defaultValues: { payload: mergeSeed },
  });

  const mergeAnalyzeMutation = useMutation({
    mutationFn: analyzeMerge,
    onMutate: () => {
      onAnalyzeStart();
    },
    onSuccess: async (result) => {
      setMergeAnalysisResult(result);
      setMergeResolutionResult(null);
      setSelectedConflict(initialConflictSelection(result));
      clearChoices();
      onAnalyzeSuccess();
      await queryClient.invalidateQueries({ queryKey: ["history"] });
    },
    onError,
  });

  const mergeResolveMutation = useMutation({
    mutationFn: resolveMerge,
    onMutate: () => {
      onResolveStart();
    },
    onSuccess: async (result) => {
      setMergeResolutionResult(result);
      setMergeAnalysisResult(null);
      setSelectedConflict(initialConflictSelection(result));
      clearChoices();
      onResolveSuccess();
      await queryClient.invalidateQueries({ queryKey: ["history"] });
    },
    onError,
  });

  const mergeRecommendedMutation = useMutation({
    mutationFn: resolveMergeRecommended,
    onMutate: () => {
      onRecommendedStart();
    },
    onSuccess: async (result) => {
      setMergeResolutionResult(result);
      setMergeAnalysisResult(null);
      setSelectedConflict(initialConflictSelection(result));
      clearChoices();
      onRecommendedSuccess();
      await queryClient.invalidateQueries({ queryKey: ["history"] });
    },
    onError,
  });

  const mergePayloadText = mergeForm.watch("payload");
  const mergePayloadPreview = useMemo(() => extractMergeSourceDiagrams(mergePayloadText), [mergePayloadText]);
  const mergeConflicts = useMemo(
    () => collectMergeConflicts(mergeAnalysisResult, mergeResolutionResult),
    [mergeAnalysisResult, mergeResolutionResult],
  );
  const selectedMergeConflict = selectMergeConflict(mergeConflicts, selectedConflict);
  const currentMergeSummary = mergeResolutionResult ?? mergeAnalysisResult;

  function runAnalyze(values: JsonFormValues) {
    mergeAnalyzeMutation.mutate(parseJson(values.payload));
  }

  function runResolve(values: JsonFormValues) {
    mergeResolveMutation.mutate(
      buildManualResolvePayload(parseJson(values.payload), nodeResolutionChoices, edgeResolutionChoices),
    );
  }

  function runRecommended(values: JsonFormValues) {
    mergeRecommendedMutation.mutate(parseJson(values.payload));
  }

  function clearChoices() {
    setNodeResolutionChoices([]);
    setEdgeResolutionChoices([]);
  }

  function resetWorkbench(options?: { resetPayload?: boolean }) {
    setMergeAnalysisResult(null);
    setMergeResolutionResult(null);
    setSelectedConflict(null);
    clearChoices();

    if (options?.resetPayload) {
      mergeForm.reset({ payload: mergeSeed });
    }
  }

  function selectNodePropertyStrategy(elementKey: string, propertyName: string, strategy: MergeResolutionStrategy) {
    setNodeResolutionChoices((choices) =>
      upsertResolutionChoice(choices, {
        elementKey,
        propertyName,
        strategy,
      }),
    );
  }

  function selectNodeElementStrategy(elementKey: string, strategy: MergeResolutionStrategy) {
    setNodeResolutionChoices((choices) =>
      upsertResolutionChoice(choices, {
        elementKey,
        strategy,
      }),
    );
  }

  function selectEdgePropertyStrategy(elementKey: string, propertyName: string, strategy: MergeResolutionStrategy) {
    setEdgeResolutionChoices((choices) =>
      upsertResolutionChoice(choices, {
        elementKey,
        propertyName,
        strategy,
      }),
    );
  }

  function selectEdgeElementStrategy(elementKey: string, strategy: MergeResolutionStrategy) {
    setEdgeResolutionChoices((choices) =>
      upsertResolutionChoice(choices, {
        elementKey,
        strategy,
      }),
    );
  }

  return {
    mergeForm,
    mergeConflicts,
    currentMergeSummary,
    selectedConflict,
    selectedMergeConflict,
    nodeResolutionChoices,
    edgeResolutionChoices,
    mergePayloadPreview,
    setSelectedConflict,
    selectNodePropertyStrategy,
    selectNodeElementStrategy,
    selectEdgePropertyStrategy,
    selectEdgeElementStrategy,
    runAnalyze: mergeForm.handleSubmit(runAnalyze),
    runResolve: mergeForm.handleSubmit(runResolve),
    runRecommended: mergeForm.handleSubmit(runRecommended),
    resetPayload: () => resetWorkbench({ resetPayload: true }),
    resetWorkbench,
    isPending:
      mergeAnalyzeMutation.isPending ||
      mergeResolveMutation.isPending ||
      mergeRecommendedMutation.isPending,
  };
}

function parseJson(value: string): unknown {
  return JSON.parse(value) as unknown;
}
