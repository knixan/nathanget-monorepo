import { zodResolver } from "@hookform/resolvers/zod";
import { useMutation } from "@tanstack/react-query";
import { createFileRoute, Link, useNavigate } from "@tanstack/react-router";
import { CircleCheck, LogOut } from "lucide-react";
import { useState } from "react";
import { useForm } from "react-hook-form";

import { Button } from "@/components/ui/button";
import { Field } from "@/components/ui/field";
import { Input } from "@/components/ui/input";
import { changePassword, signOut, useSession } from "@/lib/auth-client";
import {
  ApiError,
  changePasswordSchema,
  errorMessage,
  type ChangePasswordInput,
} from "@nathanget/api-client";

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
        Fler konto- och sekretessinställningar kommer snart. Under tiden kan du{" "}
        <Link to="/profil/redigera" className="text-primary hover:underline">
          redigera din profil
        </Link>
        .
      </p>

      <ChangePasswordSection />

      <section className="mt-10 border-t border-border pt-8">
        <Button variant="outline" disabled={logout.isPending} onClick={() => logout.mutate()}>
          <LogOut className="size-4" />
          {logout.isPending ? "Loggar ut…" : "Logga ut"}
        </Button>
        {logout.isError ? (
          <p className="mt-2 text-sm text-destructive" role="alert">
            {errorMessage(logout.error)}
          </p>
        ) : null}
      </section>
    </main>
  );
}

const emptyForm: ChangePasswordInput = {
  currentPassword: "",
  newPassword: "",
  confirmPassword: "",
};

function ChangePasswordSection() {
  const { data: user } = useSession();
  const [done, setDone] = useState(false);
  const [serverError, setServerError] = useState<string | null>(null);

  const form = useForm<ChangePasswordInput>({
    resolver: zodResolver(changePasswordSchema),
    defaultValues: emptyForm,
  });

  const onSubmit = form.handleSubmit(async ({ currentPassword, newPassword }) => {
    setServerError(null);
    setDone(false);
    try {
      await changePassword({ currentPassword, newPassword });
    } catch (error) {
      const status = error instanceof ApiError ? error.status : null;
      if (status === 401) {
        form.setError("currentPassword", { message: errorMessage(error) }, { shouldFocus: true });
      } else if (status === 400) {
        form.setError("newPassword", { message: errorMessage(error) }, { shouldFocus: true });
      } else {
        setServerError(errorMessage(error));
      }
      return;
    }
    form.reset(emptyForm);
    setDone(true);
  });

  return (
    <section className="mt-10 border-t border-border pt-8" aria-labelledby="byt-losenord">
      <h2 id="byt-losenord" className="font-display text-lg text-primary">
        Byt lösenord
      </h2>
      <p className="mt-2 text-sm text-muted-foreground">
        Du är kvar inloggad här. Alla andra inloggningar, till exempel på en annan dator eller i
        appen, loggas ut.
      </p>

      <form onSubmit={onSubmit} className="mt-6 max-w-sm space-y-4" noValidate>
        {/* Hjälper lösenordshanterare att veta vilket konto det gäller. */}
        <input
          type="text"
          autoComplete="username"
          value={user?.displayUsername ?? ""}
          readOnly
          hidden
        />

        <Field
          label="Nuvarande lösenord"
          htmlFor="currentPassword"
          error={form.formState.errors.currentPassword?.message}
        >
          <Input
            id="currentPassword"
            type="password"
            autoComplete="current-password"
            {...form.register("currentPassword")}
          />
        </Field>
        <p className="-mt-2 text-sm">
          <Link to="/forgot-password" className="text-primary hover:underline">
            Kommer du inte ihåg det?
          </Link>
        </p>

        <Field
          label="Nytt lösenord"
          htmlFor="newPassword"
          error={form.formState.errors.newPassword?.message}
        >
          <Input
            id="newPassword"
            type="password"
            autoComplete="new-password"
            {...form.register("newPassword")}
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
        {done ? (
          <p className="flex items-start gap-2 text-sm" role="status">
            <CircleCheck className="mt-0.5 size-4 shrink-0 text-cyan" aria-hidden />
            Klart! Ditt lösenord är bytt, och alla andra inloggningar har loggats ut.
          </p>
        ) : null}

        <Button type="submit" disabled={form.formState.isSubmitting}>
          {form.formState.isSubmitting ? "Sparar…" : "Byt lösenord"}
        </Button>
      </form>
    </section>
  );
}
