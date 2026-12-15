import { zodResolver } from "@hookform/resolvers/zod";
import { createFileRoute, Link, useNavigate } from "@tanstack/react-router";
import { useState } from "react";
import { useForm } from "react-hook-form";
import { z } from "zod";

import { AuthLayout } from "@/components/auth-layout";
import { Button } from "@/components/ui/button";
import { Field } from "@/components/ui/field";
import { Input } from "@/components/ui/input";
import { resendVerification, signIn } from "@/lib/auth-client";
import {
  ApiError,
  errorMessage,
  loginSchema,
  verificationEmailCooldownText,
  type LoginInput,
} from "@nathanget/api-client";

export const Route = createFileRoute("/login")({
  validateSearch: z.object({ redirect: z.string().optional() }),
  component: LoginPage,
});

function LoginPage() {
  const navigate = useNavigate();
  const { redirect: redirectTo } = Route.useSearch();
  const [serverError, setServerError] = useState<string | null>(null);
  const [rejected, setRejected] = useState<{ email: string | null } | null>(null);
  const [resent, setResent] = useState(false);

  const form = useForm<LoginInput>({
    resolver: zodResolver(loginSchema),
    defaultValues: { identifier: "", password: "" },
  });

  const onSubmit = form.handleSubmit(async (values) => {
    setServerError(null);
    setRejected(null);
    setResent(false);

    const identifier = values.identifier;
    const isEmail = identifier.includes("@");

    try {
      await signIn(values);
    } catch (error) {
      setServerError(errorMessage(error));
      // Servern säger inte om det var lösenordet som var fel eller om e-posten inte är
      // bekräftad än (då vore det ett sätt att ta reda på vem som har konto).
      if (error instanceof ApiError && error.status === 401) {
        setRejected({ email: isEmail ? identifier : null });
      }
      return;
    }

    await navigate({ to: redirectTo ?? "/" });
  });

  async function resend() {
    if (!rejected?.email) return;
    try {
      await resendVerification(rejected.email);
      setResent(true);
    } catch (error) {
      setServerError(errorMessage(error));
    }
  }

  return (
    <AuthLayout
      title="Logga in"
      footer={
        <span>
          Ny här?{" "}
          <Link to="/register" className="text-primary hover:underline">
            Bli medlem
          </Link>
        </span>
      }
    >
      <form onSubmit={onSubmit} className="space-y-4" noValidate>
        <Field
          label="E-post eller smeknamn"
          htmlFor="identifier"
          error={form.formState.errors.identifier?.message}
        >
          <Input
            id="identifier"
            autoComplete="username"
            autoCapitalize="none"
            {...form.register("identifier")}
          />
        </Field>

        <Field label="Lösenord" htmlFor="password" error={form.formState.errors.password?.message}>
          <Input
            id="password"
            type="password"
            autoComplete="current-password"
            {...form.register("password")}
          />
        </Field>

        {serverError ? (
          <p className="text-sm text-destructive" role="alert">
            {serverError}
          </p>
        ) : null}

        {rejected ? (
          <div className="space-y-2 rounded-md border border-border bg-muted p-3 text-sm">
            <p className="text-muted-foreground">
              <strong className="text-foreground">Nyss registrerad?</strong> Bekräfta din e-post
              först, med länken i mejlet vi skickade.
            </p>
            {rejected.email ? (
              resent ? (
                <p className="text-cyan">
                  Klart! Väntar din adress på att bekräftas är en ny länk på väg. Du kan få högst en
                  per {verificationEmailCooldownText}.
                </p>
              ) : (
                <Button type="button" variant="outline" size="sm" onClick={resend}>
                  Skicka ny länk
                </Button>
              )
            ) : (
              <p className="text-muted-foreground">
                Har du inte fått den? Skriv din e-postadress i stället för smeknamnet, så kan du
                skicka en ny.
              </p>
            )}
          </div>
        ) : null}

        <Button type="submit" className="w-full" disabled={form.formState.isSubmitting}>
          {form.formState.isSubmitting ? "Loggar in…" : "Logga in"}
        </Button>
      </form>
    </AuthLayout>
  );
}
