import { useMemo, useState } from "react";
import { useMutation, useQueryClient } from "@tanstack/react-query";
import { useForm } from "react-hook-form";
import { compare } from "../api";
import { compareSeed } from "../constants/seeds";
import { initialCompareSelection, selectCompareChange, type CompareSelection } from "../lib/workbench";
import type { DiagramComparisonResult } from "../types";

type JsonFormValues = {
  payload: string;
};

type UseCompareWorkbenchOptions = {
  onStart: () => void;
  onSuccess: () => void;
  onError: (reason: unknown) => void;
  onAfterCompare: () => void;
};

export function useCompareWorkbench({
  onStart,
  onSuccess,
  onError,
  onAfterCompare,
}: UseCompareWorkbenchOptions) {
  const queryClient = useQueryClient();
  const [compareResult, setCompareResult] = useState<DiagramComparisonResult | null>(null);
  const [selectedCompareChange, setSelectedCompareChange] = useState<CompareSelection>(null);

  const compareForm = useForm<JsonFormValues>({
    defaultValues: { payload: compareSeed },
  });

  const compareMutation = useMutation({
    mutationFn: compare,
    onMutate: () => {
      onStart();
    },
    onSuccess: async (result) => {
      setCompareResult(result);
      setSelectedCompareChange(initialCompareSelection(result));
      onAfterCompare();
      onSuccess();
      await queryClient.invalidateQueries({ queryKey: ["history"] });
    },
    onError,
  });

  const compareChanges = useMemo(
    () => ({
      nodes: compareResult?.modifiedNodes ?? [],
      edges: compareResult?.modifiedEdges ?? [],
    }),
    [compareResult],
  );

  const selectedCompareItem = selectCompareChange(compareChanges, selectedCompareChange);

  function runCompare(values: JsonFormValues) {
    compareMutation.mutate(parseJson(values.payload));
  }

  function resetPayload() {
    compareForm.reset({ payload: compareSeed });
  }

  return {
    compareForm,
    compareResult,
    selectedCompareChange,
    selectedCompareItem,
    setSelectedCompareChange,
    runCompare: compareForm.handleSubmit(runCompare),
    resetPayload,
    isPending: compareMutation.isPending,
  };
}

function parseJson(value: string): unknown {
  return JSON.parse(value) as unknown;
}
