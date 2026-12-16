import type * as React from "react";

import { NeonBackdrop } from "@/components/neon-frame";
import { Button } from "@/components/ui/button";
import { cn } from "@/lib/utils";

interface GlowButtonProps {
  /** Ett enda element, oftast en <Link>, som blir knappen (asChild). */
  children: React.ReactElement;
  /** "primary": bärnstensgul, för huvudvalet. "secondary": cyan kant. */
  tone?: "primary" | "secondary";
  className?: string;
}

/** Avfasad, glödande knapp i 80-talsstil. Använd högst en "primary" per vy. */
export function GlowButton({ children, tone = "primary", className }: GlowButtonProps) {
  return (
    <span className={cn("group relative isolate inline-flex", className)}>
      <NeonBackdrop
        color={tone === "primary" ? "amber" : "cyan"}
        variant={tone === "primary" ? "solid" : "outline"}
        cut={12}
        className="transition-[filter] group-hover:brightness-110 motion-reduce:transition-none"
      />
      <Button
        asChild
        variant="glow"
        size="lg"
        className={cn(
          "h-12 px-6",
          tone === "primary" ? "text-primary-foreground" : "text-foreground",
        )}
      >
        {children}
      </Button>
    </span>
  );
}
