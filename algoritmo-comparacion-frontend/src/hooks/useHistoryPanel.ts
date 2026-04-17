import { useQuery } from "@tanstack/react-query";
import { useState } from "react";
import { useForm } from "react-hook-form";
import { getHistoryEntry, listHistory } from "../api";

type HistoryFilterValues = {
  operationType: string;
};

export function useHistoryPanel() {
  const [selectedHistoryId, setSelectedHistoryId] = useState<string | null>(null);
  const [appliedHistoryFilter, setAppliedHistoryFilter] = useState("");

  const historyFilterForm = useForm<HistoryFilterValues>({
    defaultValues: { operationType: "" },
  });

  const historyQuery = useQuery({
    queryKey: ["history", appliedHistoryFilter],
    queryFn: () => listHistory(appliedHistoryFilter || undefined),
  });

  const selectedHistoryQuery = useQuery({
    queryKey: ["history-detail", selectedHistoryId],
    queryFn: () => getHistoryEntry(selectedHistoryId!),
    enabled: Boolean(selectedHistoryId),
  });

  function applyHistoryFilter(values: HistoryFilterValues) {
    setAppliedHistoryFilter(values.operationType.trim());
    setSelectedHistoryId(null);
  }

  return {
    historyFilterForm,
    historyItems: historyQuery.data ?? [],
    selectedHistoryEntry: selectedHistoryQuery.data ?? null,
    selectedHistoryId,
    setSelectedHistoryId,
    refreshHistory: () => void historyQuery.refetch(),
    applyHistoryFilter: historyFilterForm.handleSubmit(applyHistoryFilter),
    isFetching: historyQuery.isFetching,
  };
}
