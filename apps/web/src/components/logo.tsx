import { Link } from "@tanstack/react-router";

import logoSymbol from "@/assets/nathanget-symbol-v2.webp";
import { cn } from "@/lib/utils";

export function Logo({ className }: { className?: string }) {
  return (
    <Link
      to="/"
      aria-label="Näthänget – till startsidan"
      className={cn(
        "inline-flex shrink-0 items-center gap-2 transition-opacity hover:opacity-80",
        className,
      )}
    >
      <img src={logoSymbol} alt="" className="size-12" />
      <span className="font-display text-xl font-bold tracking-tight text-primary">Näthänget</span>
    </Link>
  );
}
