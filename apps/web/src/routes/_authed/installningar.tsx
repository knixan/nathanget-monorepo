import { useMutation } from "@tanstack/react-query";
import { createFileRoute, Link, useNavigate } from "@tanstack/react-router";
import { LogOut } from "lucide-react";

import { Button } from "@/components/ui/button";
import { signOut } from "@/lib/auth-client";
import { errorMessage } from "@nathanget/api-client";

export const Route = createFileRoute("/_authed/installningar")({
  component: SettingsPage,
});

function SettingsPage() {
  const navigate = useNavigate();
  const logout = useMutation({
    mutationFn: signOut,
    onSuccess: () => navigate({ to: "/" }),
  });

  return (
    <main className="mx-auto max-w-2xl px-4 py-12 sm:px-6 lg:py-16">
      <h1 className="font-display text-2xl text-primary">Inställningar</h1>
      <p className="mt-4 text-sm text-muted-foreground">
        Konto- och sekretessinställningar kommer snart. Under tiden kan du{" "}
        <Link to="/profil/redigera" className="text-primary hover:underline">
          redigera din profil
        </Link>
        .
      </p>
      <Button
        variant="outline"
        className="mt-6"
        disabled={logout.isPending}
        onClick={() => logout.mutate()}
      >
        <LogOut className="size-4" />
        {logout.isPending ? "Loggar ut…" : "Logga ut"}
      </Button>
      {logout.isError ? (
        <p className="mt-2 text-sm text-destructive" role="alert">
          {errorMessage(logout.error)}
        </p>
      ) : null}
    </main>
  );
}
