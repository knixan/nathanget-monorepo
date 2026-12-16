import { useMutation } from "@tanstack/react-query";
import { Link, useNavigate } from "@tanstack/react-router";
import { LogIn, LogOut, Menu, Settings, UserPlus, X } from "lucide-react";
import { useState } from "react";

import { Button } from "@/components/ui/button";
import { Logo } from "@/components/logo";
import { NeonBackdrop } from "@/components/neon-frame";
import { signOut, useSession } from "@/lib/auth-client";
import { isBuilt, navItems } from "@/lib/nav";
import { cn } from "@/lib/utils";

/** Ikonerna till höger: logga in/bli medlem för utloggade, inställningar/logga ut för inloggade. */
function AccountIcons() {
  const { data: user, isPending } = useSession();
  const navigate = useNavigate();
  const logout = useMutation({ mutationFn: signOut, onSuccess: () => navigate({ to: "/" }) });

  // Visa inget förrän vi vet, annars blinkar "Logga in" till för den som är inloggad.
  if (isPending) return null;

  if (user) {
    return (
      <>
        <Button asChild variant="ghost" size="icon" aria-label="Inställningar">
          <Link to="/installningar">
            <Settings className="size-5" />
          </Link>
        </Button>
        <Button
          variant="ghost"
          size="icon"
          aria-label="Logga ut"
          disabled={logout.isPending}
          onClick={() => logout.mutate()}
        >
          <LogOut className="size-5" />
        </Button>
      </>
    );
  }

  return (
    <>
      <Button asChild variant="ghost" size="icon" aria-label="Logga in">
        <Link to="/login">
          <LogIn className="size-5" />
        </Link>
      </Button>
      <Button asChild size="icon" aria-label="Bli medlem">
        <Link to="/register">
          <UserPlus className="size-5" />
        </Link>
      </Button>
    </>
  );
}

export function SiteHeader() {
  const [menuOpen, setMenuOpen] = useState(false);
  const { data: user, isPending } = useSession();

  return (
    <header className="sticky top-0 z-50 border-b border-border bg-background/95 backdrop-blur supports-backdrop-filter:bg-background/80">
      {/* Neonlinje längs underkanten */}
      <div
        aria-hidden
        className="absolute inset-x-0 -bottom-px h-px bg-linear-to-r from-transparent via-warning/60 to-transparent"
      />
      <div className="mx-auto flex h-18 max-w-7xl items-center gap-4 px-4 sm:px-6">
        <Logo />

        {/* D E S K T O P  N A V I G A T I O N */}
        <nav className="hidden flex-1 items-center justify-center gap-1 lg:flex">
          {navItems.map((item) => (
            <Link
              key={item.label}
              to={item.to}
              className="relative isolate px-3 py-1.5 font-display text-[15px] font-bold text-foreground/80 transition-colors hover:text-foreground"
              activeOptions={{ exact: true }}
              activeProps={{ className: isBuilt(item) ? "text-cyan!" : "" }}
            >
              {({ isActive }) => (
                <>
                  {isActive && isBuilt(item) ? <NeonBackdrop color="cyan" cut={8} /> : null}
                  {item.label}
                </>
              )}
            </Link>
          ))}
        </nav>

        {/* D E S K T O P  A U T H  A C T I O N S */}
        <div className="ml-auto hidden items-center gap-2 lg:flex">
          <AccountIcons />
        </div>

        {/*  M O B I L E  */}
        <div className="ml-auto flex items-center gap-1 lg:hidden">
          <AccountIcons />
          <Button
            variant="ghost"
            size="icon"
            aria-label={menuOpen ? "Stäng meny" : "Öppna meny"}
            aria-expanded={menuOpen}
            onClick={() => setMenuOpen((open) => !open)}
          >
            {menuOpen ? <X className="size-5" /> : <Menu className="size-5" />}
          </Button>
        </div>
      </div>

      {/* Mobile dropdown menu */}
      <div
        className={cn(
          "overflow-hidden border-t border-border transition-[max-height] duration-300 lg:hidden",
          menuOpen ? "max-h-128" : "max-h-0",
        )}
      >
        <nav className="grid gap-1 px-4 py-3">
          {navItems.map((item) => (
            <Link
              key={item.label}
              to={item.to}
              onClick={() => setMenuOpen(false)}
              className="flex items-center gap-3 rounded-md px-3 py-2.5 text-sm font-medium text-muted-foreground transition-colors hover:bg-accent hover:text-foreground"
              activeOptions={{ exact: true }}
              activeProps={{ className: isBuilt(item) ? "text-cyan" : "" }}
            >
              <item.icon className="size-5" aria-hidden />
              {item.label}
            </Link>
          ))}
          {user || isPending ? null : (
            <div className="mt-2 flex gap-2 border-t border-border pt-3">
              <Button
                asChild
                variant="outline"
                className="flex-1"
                onClick={() => setMenuOpen(false)}
              >
                <Link to="/login">
                  <LogIn className="size-4" />
                  Logga in
                </Link>
              </Button>
              <Button asChild className="flex-1" onClick={() => setMenuOpen(false)}>
                <Link to="/register">
                  <UserPlus className="size-4" />
                  Bli medlem
                </Link>
              </Button>
            </div>
          )}
        </nav>
      </div>
    </header>
  );
}
