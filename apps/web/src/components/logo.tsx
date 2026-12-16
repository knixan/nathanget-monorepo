import { Link } from "@tanstack/react-router";

// Flamman från logga.png i en pratbubbla (#72), 256 × 256 px.
import logoSymbol from "@/assets/nathanget-logga-v3.webp";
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
      <img src={logoSymbol} alt="" className="size-10 sm:size-12" />
      <span className="font-display text-xl font-black text-foreground italic sm:text-2xl">
        Näthänget
      </span>
    </Link>
  );
}
