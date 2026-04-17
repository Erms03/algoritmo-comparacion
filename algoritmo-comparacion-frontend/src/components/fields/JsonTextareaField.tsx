import type { UseFormRegisterReturn } from "react-hook-form";

type JsonTextareaFieldProps = {
  field: UseFormRegisterReturn<"payload">;
  minHeightClassName?: string;
};

export function JsonTextareaField({
  field,
  minHeightClassName = "min-h-[540px]",
}: JsonTextareaFieldProps) {
  return (
    <textarea
      {...field}
      className={`${minHeightClassName} w-full flex-1 resize-y rounded-[24px] border border-white/10 bg-slate-950/90 p-5 font-mono text-sm leading-6 text-slate-100 outline-none placeholder:text-slate-500 focus:border-orange-300/40`}
      spellCheck={false}
    />
  );
}
