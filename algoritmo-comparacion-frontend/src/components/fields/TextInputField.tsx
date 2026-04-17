import type { UseFormRegisterReturn } from "react-hook-form";

type TextInputFieldProps = {
  field: UseFormRegisterReturn<"operationType">;
  placeholder: string;
};

export function TextInputField({ field, placeholder }: TextInputFieldProps) {
  return (
    <input
      {...field}
      className="w-full rounded-2xl border border-white/10 bg-slate-950/80 px-4 py-3 text-sm text-slate-100 outline-none ring-0 placeholder:text-slate-500 focus:border-orange-300/40"
      placeholder={placeholder}
    />
  );
}
