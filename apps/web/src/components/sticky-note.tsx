import { Link } from "@tanstack/react-router";
import type { LucideIcon } from "lucide-react";
import type * as React from "react";

import { NeonBackdrop } from "@/components/neon-frame";
import { cn } from "@/lib/utils";

const noteColors = {
  cyan: "var(--note-cyan)",
  pink: "var(--note-pink)",
  yellow: "var(--note-yellow)",
  lavender: "var(--note-lavender)",
  mint: "var(--note-mint)",
  peach: "var(--note-peach)",
} as const;

export type NoteColor = keyof typeof noteColors;

// Lapparna lutar lite åt olika håll. Bara när användaren inte bett om mindre rörelse.
const tilts = [
  "motion-safe:-rotate-2",
  "motion-safe:rotate-1",
  "motion-safe:-rotate-1",
  "motion-safe:rotate-2",
];

interface StickyNoteProps {
  color: NoteColor;
  icon: LucideIcon;
  title: string;
  children: React.ReactNode;
  /** Länk till sidan. Utan länk är lappen bara information. */
  to?: string;
  /** Vilken lutning lappen får (räknas runt). */
  tilt?: number;
}

/** Pastellfärgad klisterlapp med tejp och vikt hörn. */
export function StickyNote({ color, icon: Icon, title, children, to, tilt = 0 }: StickyNoteProps) {
  const note = (
    <div className={cn("relative h-full", tilts[tilt % tilts.length])}>
      {/* Skuggan ligger på ett omslag: clip-path på själva lappen skulle klippa bort den. */}
      <div className="h-full drop-shadow-[0_10px_12px_rgb(0_0_0/0.55)]">
        <div
          className="relative flex h-full flex-col gap-2 px-4 pt-6 pb-7 text-note-foreground [clip-path:polygon(0_0,100%_0,100%_calc(100%-22px),calc(100%-22px)_100%,0_100%)]"
          style={{ backgroundColor: noteColors[color] }}
        >
          <Icon className="size-8" strokeWidth={1.75} aria-hidden />
          <h3 className="font-display text-lg leading-tight font-black italic sm:text-xl xl:text-2xl">
            {title}
          </h3>
          <p className="text-sm leading-snug">{children}</p>
          {/* Det vikta hörnet */}
          <span
            aria-hidden
            className="absolute right-0 bottom-0 size-[22px]"
            style={{
              background: `linear-gradient(to bottom right, color-mix(in srgb, ${noteColors[color]} 70%, black) 50%, transparent 50%)`,
            }}
          />
        </div>
      </div>
      {/* Tejpen */}
      <span
        aria-hidden
        className="absolute -top-3 left-1/2 h-6 w-16 -translate-x-1/2 -rotate-3 bg-white/45 shadow-sm"
      />
    </div>
  );

  if (!to) return note;

  return (
    <Link to={to} className="group relative isolate block h-full outline-none">
      {/* Cyan ram när man håller musen över eller tabbar till lappen. */}
      <NeonBackdrop
        color="cyan"
        className="-inset-3 opacity-0 transition-opacity group-hover:opacity-100 group-focus-visible:opacity-100 motion-reduce:transition-none"
      />
      {note}
    </Link>
  );
}
