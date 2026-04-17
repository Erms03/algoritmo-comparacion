type EmptyStateProps = {
  title: string;
  body: string;
};

export function EmptyState({ title, body }: EmptyStateProps) {
  return (
    <div className="rounded-[24px] border border-dashed border-white/12 bg-white/[0.02] p-6">
      <h3 className="text-lg font-semibold text-slate-50">{title}</h3>
      <p className="mt-2 max-w-2xl text-sm text-slate-400">{body}</p>
    </div>
  );
}
