import type * as React from "react";

import { cn } from "@/lib/utils";

const frameColors = {
  cyan: "var(--cyan)",
  pink: "var(--warning)",
  amber: "var(--primary)",
} as const;

export type NeonColor = keyof typeof frameColors;

interface NeonBackdropProps {
  color: NeonColor;
  /** "outline": glödande kant med mörk yta innanför. "solid": hela ytan i färgen. */
  variant?: "outline" | "solid";
  /** Storleken på de avfasade hörnen i px. */
  cut?: number;
  className?: string;
}

/**
 * Den glödande, avfasade formen bakom ett innehåll. Lägg den i en förälder med
 * `relative isolate`. Glöden (drop-shadow) sitter på ett eget lager, eftersom
 * clip-path annars klipper bort den – och så att texten ovanpå inte glöder.
 */
export function NeonBackdrop({
  color,
  variant = "outline",
  cut = 14,
  className,
}: NeonBackdropProps) {
  const style = {
    "--frame": frameColors[color],
    "--cut": `${cut}px`,
    filter: "drop-shadow(0 0 6px color-mix(in srgb, var(--frame) 65%, transparent))",
  } as React.CSSProperties;

  return (
    <span
      aria-hidden
      className={cn("pointer-events-none absolute inset-0 -z-10", className)}
      style={style}
    >
      <span className="chamfer absolute inset-0 bg-(--frame)" />
      {variant === "outline" ? (
        <span className="chamfer absolute inset-0.5 bg-background/90" />
      ) : null}
    </span>
  );
}

interface NeonFrameProps extends React.ComponentProps<"div"> {
  color: NeonColor;
  cut?: number;
}

/** En panel med glödande kant och avfasade hörn. */
export function NeonFrame({ color, cut, className, children, ...props }: NeonFrameProps) {
  return (
    <div className={cn("relative isolate", className)} {...props}>
      <NeonBackdrop color={color} cut={cut} />
      {children}
    </div>
  );
}
