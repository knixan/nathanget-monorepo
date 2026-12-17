import { Link } from "@tanstack/react-router";
import { ArrowRight, LogIn, UserPlus } from "lucide-react";

import heroMobileUrl from "@/assets/hero-mobile-v2.webp";
import heroUrl from "@/assets/hero-v2.webp";
import { GlowButton } from "@/components/glow-button";
import { NeonFrame } from "@/components/neon-frame";
import { useSession } from "@/lib/auth-client";
import { cn } from "@/lib/utils";
import { MIN_AGE } from "@nathanget/api-client";

const INTRO =
  "Näthänget – mötesplatsen för dig som vill träffa nya människor, snacka, dela intressen och ha kul online. Var dig själv – utan filter.";

const HERO_ALT = "Ungdomar vid en lägereld och ett klotterplank med färgglada lappar i skogen";

/** Horisontlinjen och rutnätet under den. Bara dekoration. Tonar ut åt höger. */
function Grid({ className }: { className?: string }) {
  return (
    <div
      aria-hidden
      className={cn(
        "pointer-events-none overflow-hidden mask-[linear-gradient(to_right,black_55%,transparent)]",
        className,
      )}
    >
      <div className="absolute inset-x-0 top-0 h-px bg-warning/80 shadow-[0_0_12px_var(--warning)]" />
      {/* Högre än behållaren: perspektivet trycker ihop ytan, så linjerna ska nå upp till horisonten. */}
      <div className="synth-grid absolute -inset-x-1/2 -top-full bottom-0" />
    </div>
  );
}

/**
 * Dator: horisonten direkt under knapparna, i innehållets bredd, med solen stående på den
 * till höger om texten. Solen ligger aldrig bakom brödtext: den gör texten svår att läsa.
 */
function Horizon() {
  return (
    <div aria-hidden className="pointer-events-none relative mt-10 h-24 w-full max-w-3xl">
      {/* Glöden på ett omslag: mask-image på solen skulle annars klippa bort den. */}
      {/* Bara på breda skärmar: smalare än 1280 px hamnar solen över personerna i bilden. */}
      <div className="absolute bottom-full left-[62%] hidden drop-shadow-[0_0_22px_var(--warning)] xl:block">
        <div className="synth-sun size-28 opacity-85" />
      </div>
      <Grid className="absolute inset-0" />
    </div>
  );
}

function Heading() {
  return (
    <div className="relative space-y-1">
      {/* Vanlig text i koden, versaler med CSS: skärmläsare kan bokstavera ord i versaler. */}
      <p className="font-display text-lg font-black tracking-wide text-cyan uppercase italic drop-shadow-[0_0_10px_var(--cyan)] sm:text-xl lg:text-2xl">
        Välkommen till
      </p>
      <h1 className="font-display text-5xl leading-none font-black text-foreground uppercase italic drop-shadow-[0_2px_18px_rgb(255_79_163/0.45)] sm:text-6xl xl:text-8xl">
        Näthänget
      </h1>
    </div>
  );
}

function AgeBadge({ className }: { className?: string }) {
  return (
    <NeonFrame
      color="pink"
      cut={16}
      className={cn("motion-safe:-rotate-6 px-5 py-2 text-center font-display italic", className)}
    >
      <span className="block text-xs font-black tracking-wide text-cyan uppercase sm:text-sm">
        Åldersgräns
      </span>
      <span className="block text-2xl leading-none font-black text-foreground uppercase sm:text-4xl">
        {MIN_AGE} år
      </span>
    </NeonFrame>
  );
}

function Actions() {
  const { data: user, isPending } = useSession();
  // Visa inga knappar förrän vi vet, annars blinkar "Bli medlem" till för den som är inloggad.
  if (isPending) return <div className="h-12" />;

  if (user) {
    return (
      <GlowButton className="self-start">
        <Link to="/profil">
          Till din profil
          <ArrowRight className="size-5" />
        </Link>
      </GlowButton>
    );
  }

  return (
    <div className="flex flex-wrap gap-4">
      <GlowButton>
        <Link to="/register">
          <UserPlus className="size-5" />
          Bli medlem
        </Link>
      </GlowButton>
      <GlowButton tone="secondary">
        <Link to="/login">
          <LogIn className="size-5" />
          Logga in
        </Link>
      </GlowButton>
    </div>
  );
}

export function Hero() {
  return (
    <section className="w-full overflow-hidden">
      {/* Dator: bilden till höger, texten och synthwave-solen till vänster */}
      <div className="relative isolate hidden w-full lg:block">
        <img
          src={heroUrl}
          alt={HERO_ALT}
          className="absolute inset-y-0 right-0 -z-20 h-full w-[78%] object-cover object-right"
          loading="eager"
        />
        <div className="absolute inset-0 -z-10 bg-linear-to-r from-background from-30% via-background/60 via-45% to-transparent to-65%" />
        <div className="absolute inset-x-0 bottom-0 -z-10 h-12 bg-linear-to-t from-background to-transparent" />
        <div className="mx-auto max-w-7xl px-6 pt-20">
          <div className="flex flex-col gap-6">
            <Heading />
            <p className="max-w-md text-lg leading-relaxed text-foreground/90">{INTRO}</p>
            <Actions />
          </div>
          <Horizon />
        </div>
        <AgeBadge className="absolute top-8 right-8" />
      </div>

      {/* Mobil: rubrik → bild → text */}
      <div className="lg:hidden">
        <div className="relative isolate px-4 pt-8 pb-16">
          <Grid className="absolute inset-x-0 bottom-0 -z-10 h-[26%] opacity-70" />
          <Heading />
        </div>
        <div className="relative">
          <img src={heroMobileUrl} alt={HERO_ALT} className="w-full object-cover" loading="eager" />
          <AgeBadge className="absolute top-3 right-3 scale-75 origin-top-right" />
        </div>
        <div className="space-y-6 px-4 pt-6 pb-2">
          <p className="leading-relaxed text-foreground/90">{INTRO}</p>
          <Actions />
        </div>
      </div>
    </section>
  );
}
