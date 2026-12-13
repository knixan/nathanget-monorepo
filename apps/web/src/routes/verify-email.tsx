import { useMutation } from "@tanstack/react-query";
import { createFileRoute, Link } from "@tanstack/react-router";
import { z } from "zod";

import { AuthLayout } from "@/components/auth-layout";
import { Button } from "@/components/ui/button";
import { verifyEmail } from "@/lib/auth-client";
import { errorMessage } from "@nathanget/api-client";

export const Route = createFileRoute("/verify-email")({
  validateSearch: z.object({
    userId: z.string().catch(""),
    token: z.string().catch(""),
  }),
  component: VerifyEmailPage,
});

function VerifyEmailPage() {
  const { userId, token } = Route.useSearch();
  const mutation = useMutation({ mutationFn: verifyEmail });

  if (mutation.isSuccess) {
    return (
      <AuthLayout title="E-post bekräftad" description="Din e-postadress är nu bekräftad.">
        <Button asChild className="w-full">
          {mutation.data ? (
            <Link to="/profil">Till din profil</Link>
          ) : (
            <Link to="/login">Till inloggningen</Link>
          )}
        </Button>
      </AuthLayout>
    );
  }

  if (mutation.isError || !userId || !token) {
    return (
      <AuthLayout
        title="Verifieringen misslyckades"
        description={
          mutation.isError ? errorMessage(mutation.error) : "Länken är ogiltig eller har gått ut."
        }
      >
        <p className="mb-4 text-sm text-muted-foreground">
          Logga in med din e-postadress så kan du skicka en ny länk.
        </p>
        <Button asChild className="w-full">
          <Link to="/login">Till inloggningen</Link>
        </Button>
      </AuthLayout>
    );
  }

  // En knapp i stället för att bekräfta direkt: mejlprogram som öppnar länkar i förväg
  // ska inte kunna aktivera kontot.
  return (
    <AuthLayout title="Bekräfta din e-post" description="Ett klick kvar, sedan är du inne.">
      <Button
        className="w-full"
        disabled={mutation.isPending}
        onClick={() => mutation.mutate({ userId, token })}
      >
        {mutation.isPending ? "Bekräftar…" : "Bekräfta och logga in"}
      </Button>
    </AuthLayout>
  );
}
