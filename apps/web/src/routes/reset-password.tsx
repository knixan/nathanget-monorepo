import { zodResolver } from "@hookform/resolvers/zod";
import { createFileRoute, Link, useNavigate } from "@tanstack/react-router";
import { useState } from "react";
import { useForm } from "react-hook-form";
import { z } from "zod";

import { AuthLayout } from "@/components/auth-layout";
import { Button } from "@/components/ui/button";
import { Field } from "@/components/ui/field";
import { Input } from "@/components/ui/input";
import { resetPassword } from "@/lib/auth-client";
import {
  ApiError,
  errorMessage,
  resetPasswordSchema,
  type ResetPasswordInput,
} from "@nathanget/api-client";

export const Route = createFileRoute("/reset-password")({
  validateSearch: z.object({ token: z.string().catch("") }),
  component: ResetPasswordPage,
});

function ResetPasswordPage() {
  const { token } = Route.useSearch();
  const [invalid, setInvalid] = useState(!token);

  if (invalid) {
    return (
      <AuthLayout
        title="Länken fungerar inte"
        description="Den är ogiltig, har gått ut eller har redan använts."
      >
        <p className="mb-4 text-sm text-muted-foreground">
          Be om en ny länk, så skickar vi den till din e-post.
        </p>
        <div className="space-y-2">
          <Button asChild className="w-full">
            <Link to="/forgot-password">Skicka en ny länk</Link>
          </Button>
          <Button asChild variant="outline" className="w-full">
            <Link to="/login">Logga in</Link>
          </Button>
        </div>
      </AuthLayout>
    );
  }

  return <ResetPasswordForm token={token} onInvalidLink={() => setInvalid(true)} />;
}

interface ResetPasswordFormProps {
  token: string;
  onInvalidLink: () => void;
}

function ResetPasswordForm({ token, onInvalidLink }: ResetPasswordFormProps) {
  const navigate = useNavigate();
  const [serverError, setServerError] = useState<string | null>(null);

  const form = useForm<ResetPasswordInput>({
    resolver: zodResolver(resetPasswordSchema),
    defaultValues: { password: "", confirmPassword: "" },
  });

  const onSubmit = form.handleSubmit(async ({ password }) => {
    setServerError(null);
    try {
      await resetPassword({ token, password });
    } catch (error) {
      const status = error instanceof ApiError ? error.status : null;
      if (status === 404) {
        onInvalidLink();
      } else if (status === 400) {
        form.setError("password", { message: errorMessage(error) }, { shouldFocus: true });
      } else {
        setServerError(errorMessage(error));
      }
      return;
    }
    // replace: länken ska inte ligga kvar i historiken.
    await navigate({ to: "/login", search: { reset: true }, replace: true });
  });

  return (
    <AuthLayout
      title="Välj ett nytt lösenord"
      description="När du har sparat loggas du ut överallt, och du loggar in igen med det nya lösenordet."
    >
      <form onSubmit={onSubmit} className="space-y-4" noValidate>
        <Field
          label="Nytt lösenord"
          htmlFor="password"
          error={form.formState.errors.password?.message}
        >
          <Input
            id="password"
            type="password"
            autoComplete="new-password"
            autoFocus
            {...form.register("password")}
          />
        </Field>

        <Field
          label="Bekräfta nytt lösenord"
          htmlFor="confirmPassword"
          error={form.formState.errors.confirmPassword?.message}
        >
          <Input
            id="confirmPassword"
            type="password"
            autoComplete="new-password"
            {...form.register("confirmPassword")}
          />
        </Field>

        {serverError ? (
          <p className="text-sm text-destructive" role="alert">
            {serverError}
          </p>
        ) : null}

        <Button type="submit" className="w-full" disabled={form.formState.isSubmitting}>
          {form.formState.isSubmitting ? "Sparar…" : "Spara nytt lösenord"}
        </Button>
      </form>
    </AuthLayout>
  );
}
