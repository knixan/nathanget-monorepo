import { zodResolver } from "@hookform/resolvers/zod";
import { createFileRoute, Link } from "@tanstack/react-router";
import { useState } from "react";
import { useForm } from "react-hook-form";
import { z } from "zod";

import { AuthLayout } from "@/components/auth-layout";
import { Button } from "@/components/ui/button";
import { Field } from "@/components/ui/field";
import { Input } from "@/components/ui/input";
import { verifyEmail } from "@/lib/auth-client";
import {
  ApiError,
  errorMessage,
  verifyEmailSchema,
  type VerifyEmailInput,
} from "@nathanget/api-client";

export const Route = createFileRoute("/verify-email")({
  validateSearch: z.object({ token: z.string().catch("") }),
  component: VerifyEmailPage,
});

function VerifyEmailPage() {
  const { token } = Route.useSearch();
  const [status, setStatus] = useState<"form" | "done" | "invalid">(token ? "form" : "invalid");

  if (status === "done") {
    return (
      <AuthLayout title="Välkommen!" description="Din e-post är bekräftad och ditt konto är klart.">
        <Button asChild className="w-full">
          <Link to="/profil">Till din profil</Link>
        </Button>
      </AuthLayout>
    );
  }

  if (status === "invalid") {
    return (
      <AuthLayout title="Länken fungerar inte" description="Den är ogiltig eller har gått ut.">
        <p className="mb-4 text-sm text-muted-foreground">
          Har du redan bekräftat din e-post? Då är det bara att logga in. Annars kan du registrera
          dig igen.
        </p>
        <div className="space-y-2">
          <Button asChild className="w-full">
            <Link to="/login">Logga in</Link>
          </Button>
          <Button asChild variant="outline" className="w-full">
            <Link to="/register">Registrera dig igen</Link>
          </Button>
        </div>
      </AuthLayout>
    );
  }

  return (
    <VerifyEmailForm
      token={token}
      onDone={() => setStatus("done")}
      onInvalidLink={() => setStatus("invalid")}
    />
  );
}

interface VerifyEmailFormProps {
  token: string;
  onDone: () => void;
  onInvalidLink: () => void;
}

function VerifyEmailForm({ token, onDone, onInvalidLink }: VerifyEmailFormProps) {
  const [serverError, setServerError] = useState<string | null>(null);
  const [usernameTaken, setUsernameTaken] = useState(false);

  const form = useForm<VerifyEmailInput>({
    resolver: zodResolver(verifyEmailSchema),
    defaultValues: { password: "" },
  });

  const onSubmit = form.handleSubmit(async (values) => {
    setServerError(null);
    try {
      await verifyEmail({ token, ...values });
    } catch (error) {
      const status = error instanceof ApiError ? error.status : null;
      if (status === 404) {
        onInvalidLink();
      } else if (status === 401) {
        form.setError("password", { message: errorMessage(error) }, { shouldFocus: true });
      } else if (status === 409) {
        setUsernameTaken(true);
        form.setError("username", { message: errorMessage(error) });
      } else {
        setServerError(errorMessage(error));
      }
      return;
    }
    onDone();
  });

  return (
    <AuthLayout
      title="Bekräfta din e-post"
      description={
        usernameTaken
          ? "Någon annan hann före med ditt smeknamn. Välj ett nytt, så är du klar."
          : "Skriv lösenordet du valde när du registrerade dig. Då vet vi att det är du."
      }
      footer={
        <span>
          Glömt vad du valde?{" "}
          <Link to="/register" className="text-primary hover:underline">
            Registrera dig igen
          </Link>
        </span>
      }
    >
      <form onSubmit={onSubmit} className="space-y-4" noValidate>
        {usernameTaken ? (
          <Field
            label="Nytt smeknamn"
            htmlFor="username"
            error={form.formState.errors.username?.message}
          >
            <Input id="username" autoComplete="username" autoFocus {...form.register("username")} />
          </Field>
        ) : null}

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

        <Button type="submit" className="w-full" disabled={form.formState.isSubmitting}>
          {form.formState.isSubmitting ? "Bekräftar…" : "Bekräfta och logga in"}
        </Button>
        <p className="text-xs text-muted-foreground">
          Har du inte registrerat dig på Näthänget? Då kan du stänga sidan. Inget konto skapas.
        </p>
      </form>
    </AuthLayout>
  );
}
