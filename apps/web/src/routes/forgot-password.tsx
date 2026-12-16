import { zodResolver } from "@hookform/resolvers/zod";
import { createFileRoute, Link } from "@tanstack/react-router";
import { useState } from "react";
import { useForm } from "react-hook-form";

import { AuthLayout } from "@/components/auth-layout";
import { Button } from "@/components/ui/button";
import { Field } from "@/components/ui/field";
import { Input } from "@/components/ui/input";
import { forgotPassword } from "@/lib/auth-client";
import {
  errorMessage,
  forgotPasswordSchema,
  PASSWORD_RESET_EMAIL_COOLDOWN_MINUTES,
  PASSWORD_RESET_LINK_MINUTES,
  type ForgotPasswordInput,
} from "@nathanget/api-client";

export const Route = createFileRoute("/forgot-password")({
  component: ForgotPasswordPage,
});

function ForgotPasswordPage() {
  const [sentTo, setSentTo] = useState<string | null>(null);
  const [serverError, setServerError] = useState<string | null>(null);

  const form = useForm<ForgotPasswordInput>({
    resolver: zodResolver(forgotPasswordSchema),
    defaultValues: { email: "" },
  });

  const onSubmit = form.handleSubmit(async ({ email }) => {
    setServerError(null);
    try {
      await forgotPassword(email);
    } catch (error) {
      setServerError(errorMessage(error));
      return;
    }
    setSentTo(email);
  });

  const footer = (
    <span>
      Kom du på det?{" "}
      <Link to="/login" className="text-primary hover:underline">
        Logga in
      </Link>
    </span>
  );

  // Servern säger inte om adressen har ett konto, så texten gör det inte heller.
  if (sentTo) {
    return (
      <AuthLayout title="Kolla din inkorg" footer={footer}>
        <div className="space-y-3 text-sm text-muted-foreground">
          <p>
            Har <strong className="break-all text-foreground">{sentTo}</strong> ett konto på
            Näthänget har vi skickat en länk dit. Öppna den och välj ett nytt lösenord. Länken
            gäller i {PASSWORD_RESET_LINK_MINUTES} minuter.
          </p>
          <p>
            Inget mejl? Titta i skräpposten och kontrollera att adressen är rätt. Du kan få ett nytt
            mejl efter {PASSWORD_RESET_EMAIL_COOLDOWN_MINUTES} minuter.
          </p>
          <p>
            Har du inte bekräftat din e-post än? Då har du inget konto ännu.{" "}
            <Link to="/register" className="text-primary hover:underline">
              Registrera dig igen
            </Link>
            .
          </p>
        </div>
        <Button
          type="button"
          variant="outline"
          className="mt-4 w-full"
          onClick={() => setSentTo(null)}
        >
          Skriv en annan adress
        </Button>
      </AuthLayout>
    );
  }

  return (
    <AuthLayout
      title="Glömt lösenordet?"
      description="Skriv e-postadressen du registrerade dig med, så skickar vi en länk där du kan välja ett nytt lösenord."
      footer={footer}
    >
      <form onSubmit={onSubmit} className="space-y-4" noValidate>
        <Field label="E-post" htmlFor="email" error={form.formState.errors.email?.message}>
          <Input
            id="email"
            type="email"
            autoComplete="email"
            autoCapitalize="none"
            {...form.register("email")}
          />
        </Field>

        {serverError ? (
          <p className="text-sm text-destructive" role="alert">
            {serverError}
          </p>
        ) : null}

        <Button type="submit" className="w-full" disabled={form.formState.isSubmitting}>
          {form.formState.isSubmitting ? "Skickar…" : "Skicka länk"}
        </Button>
      </form>
    </AuthLayout>
  );
}
