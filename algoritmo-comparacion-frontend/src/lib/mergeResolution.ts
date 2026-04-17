import type { ConflictResolutionChoiceDraft, DiagramModel, MergeResolutionStrategy } from "../types";

type MergePayloadBase = {
  base: DiagramModel;
  left: DiagramModel;
  right: DiagramModel;
};

export function upsertResolutionChoice(
  existingChoices: ConflictResolutionChoiceDraft[],
  nextChoice: ConflictResolutionChoiceDraft,
) {
  const scopedChoices = existingChoices.filter((choice) => choice.elementKey !== nextChoice.elementKey);

  if (nextChoice.propertyName) {
    const remainingForElement = existingChoices.filter(
      (choice) =>
        choice.elementKey === nextChoice.elementKey &&
        choice.propertyName &&
        choice.propertyName !== nextChoice.propertyName,
    );

    return [...scopedChoices, ...remainingForElement, nextChoice];
  }

  return [...scopedChoices, nextChoice];
}

export function removeResolutionChoice(
  existingChoices: ConflictResolutionChoiceDraft[],
  elementKey: string,
  propertyName?: string | null,
) {
  return existingChoices.filter(
    (choice) => !(choice.elementKey === elementKey && (choice.propertyName ?? null) === (propertyName ?? null)),
  );
}

export function getSelectedStrategy(
  choices: ConflictResolutionChoiceDraft[],
  elementKey: string,
  propertyName?: string | null,
): MergeResolutionStrategy | null {
  return (
    choices.find(
      (choice) => choice.elementKey === elementKey && (choice.propertyName ?? null) === (propertyName ?? null),
    )?.strategy ?? null
  );
}

export function buildManualResolvePayload(
  payload: unknown,
  nodeChoices: ConflictResolutionChoiceDraft[],
  edgeChoices: ConflictResolutionChoiceDraft[],
) {
  const mergePayload = payload as Partial<MergePayloadBase>;

  return {
    base: mergePayload.base,
    left: mergePayload.left,
    right: mergePayload.right,
    nodeChoices,
    edgeChoices,
  };
}

export function extractMergeSourceDiagrams(payloadText: string): Partial<MergePayloadBase> | null {
  try {
    return JSON.parse(payloadText) as Partial<MergePayloadBase>;
  } catch {
    return null;
  }
}
