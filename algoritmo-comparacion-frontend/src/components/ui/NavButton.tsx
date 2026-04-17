type NavButtonProps = {
  active: boolean;
  onClick: () => void;
  children: string;
};

export function NavButton({ active, onClick, children }: NavButtonProps) {
  return (
    <button
      className={`w-full rounded-full px-4 py-3 text-left text-sm font-medium transition ${
        active
          ? "bg-linear-to-r from-orange-400 to-amber-300 text-slate-950"
          : "border border-white/10 bg-white/[0.03] text-slate-200 hover:border-orange-300/40 hover:text-white"
      }`}
      onClick={onClick}
    >
      {children}
    </button>
  );
}
