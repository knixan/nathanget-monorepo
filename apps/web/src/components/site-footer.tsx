import { Link } from "@tanstack/react-router";

const footerLinks = [
  { label: "Om oss", to: "/" },
  { label: "Villkor", to: "/villkor" },
  { label: "Integritetspolicy", to: "/integritetspolicy" },
  { label: "Kontakta oss", to: "/" },
] as const;

/** Berg i två lager och ett rutnät mot horisonten. Bara dekoration. */
function Horizon() {
  return (
    <div aria-hidden className="pointer-events-none absolute inset-0 -z-10 overflow-hidden">
      <svg
        viewBox="0 0 1200 120"
        preserveAspectRatio="none"
        className="absolute inset-x-0 bottom-10 h-24 w-full"
      >
        <path
          d="M0 120 L0 70 L90 40 L170 75 L260 30 L350 80 L430 50 L520 85 L610 35 L700 70 L790 45 L880 80 L960 40 L1050 75 L1130 50 L1200 65 L1200 120 Z"
          fill="var(--accent)"
        />
        <path
          d="M0 120 L0 95 L120 70 L230 100 L340 75 L450 105 L560 80 L680 102 L800 78 L920 104 L1040 82 L1200 98 L1200 120 Z"
          fill="var(--muted)"
        />
      </svg>
      <div className="absolute inset-x-0 bottom-10 h-px bg-warning/50 shadow-[0_0_10px_var(--warning)]" />
      <div className="absolute inset-x-0 bottom-0 h-10 overflow-hidden">
        <div className="synth-grid absolute -inset-x-1/4 top-0 bottom-0 opacity-50" />
      </div>
    </div>
  );
}

export function SiteFooter() {
  return (
    <footer className="relative isolate mt-6 pt-24">
      <Horizon />
      <div className="mx-auto flex max-w-7xl flex-col items-center gap-4 px-4 pb-6 sm:flex-row sm:justify-between sm:px-6">
        <p className="font-display text-sm font-bold text-foreground">© Näthänget</p>
        <nav className="flex flex-wrap items-center justify-center gap-y-2">
          {footerLinks.map((link, index) => (
            <Link
              key={link.label}
              to={link.to}
              className={
                index === 0
                  ? "px-4 text-sm text-foreground/80 transition-colors hover:text-foreground"
                  : "border-primary/80 px-4 text-sm text-foreground/80 transition-colors hover:text-foreground sm:border-l-2"
              }
            >
              {link.label}
            </Link>
          ))}
        </nav>
      </div>
    </footer>
  );
}
