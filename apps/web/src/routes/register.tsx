import { zodResolver } from "@hookform/resolvers/zod";
import { createFileRoute, Link } from "@tanstack/react-router";
import { MailCheck } from "lucide-react";
import { useState } from "react";
import { Controller, useForm } from "react-hook-form";

import { AuthLayout } from "@/components/auth-layout";
import { TermsCheckbox } from "@/components/terms-checkbox";
import { Button } from "@/components/ui/button";
import { Field } from "@/components/ui/field";
import { Input } from "@/components/ui/input";
import { SegmentedControl } from "@/components/ui/segmented-control";
import { resendVerification, signUp } from "@/lib/auth-client";
import {
  ApiError,
  errorMessage,
  registerSchema,
  sexAssignedAtBirthValues,
  toDateString,
  verificationEmailCooldownText,
  type RegisterInput,
} from "@nathanget/api-client";

export const Route = createFileRoute("/register")({
  component: RegisterPage,
});

const today = toDateString(new Date());

const sexOptions = sexAssignedAtBirthValues.map((value) => ({
  value,
  label: value.charAt(0).toUpperCase() + value.slice(1),
}));

function RegisterPage() {
  const [serverError, setServerError] = useState<string | null>(null);
  const [registeredEmail, setRegisteredEmail] = useState<string | null>(null);
  const [resent, setResent] = useState(false);

  const form = useForm<RegisterInput>({
    resolver: zodResolver(registerSchema),
    defaultValues: {
      username: "",
      firstName: "",
      email: "",
      password: "",
      confirmPassword: "",
      birthDate: "",
      acceptTerms: false,
    },
  });

  const onSubmit = form.handleSubmit(async (values) => {
    setServerError(null);
    try {
      await signUp(values);
    } catch (error) {
      // 409 = upptaget smeknamn: visa felet vid fältet.
      if (error instanceof ApiError && error.status === 409) {
        form.setError("username", { message: error.message });
      } else {
        setServerError(errorMessage(error));
      }
      return;
    }

    // Obs: en adress som redan har ett konto ger samma svar (servern avslöjar inte vilka som
    // har konton), men ett annat mejl. Texten nedan måste därför stämma i båda fallen.
    setRegisteredEmail(values.email);
    // Formuläret är långt. Utan det här hamnar texten om mejlet ovanför skärmen på en telefon.
    window.scrollTo(0, 0);
  });

  async function resend() {
    if (!registeredEmail) return;
    try {
      await resendVerification(registeredEmail);
      setResent(true);
    } catch (error) {
      setServerError(errorMessage(error));
    }
  }

  if (registeredEmail) {
    return (
      <AuthLayout
        title="Kolla din mejl"
        description="Ett sista steg innan du kommer in."
        footer={
          <Link to="/login" className="text-primary hover:underline">
            Till inloggningen
          </Link>
        }
      >
        <div className="space-y-4 text-sm text-muted-foreground">
          <MailCheck className="size-8 text-cyan" aria-hidden />
          <p>
            Vi har skickat ett mejl till{" "}
            <strong className="break-words text-foreground">{registeredEmail}</strong>. Öppna länken
            och skriv lösenordet du nyss valde, så är ditt konto klart.
          </p>

          <div className="space-y-2 rounded-md border border-border bg-muted p-3">
            <p className="font-medium text-foreground">Ingen mejl inom några minuter?</p>
            <ul className="list-disc space-y-1 pl-4">
              <li>Kolla skräpposten.</li>
              <li>
                Har du redan ett konto?{" "}
                <Link to="/login" className="text-primary hover:underline">
                  Logga in
                </Link>{" "}
                istället.
              </li>
              <li>
                Blev adressen eller lösenordet fel?{" "}
                <button
                  type="button"
                  className="cursor-pointer text-primary hover:underline"
                  onClick={() => {
                    setRegisteredEmail(null);
                    setResent(false);
                    setServerError(null);
                  }}
                >
                  Ändra och skicka igen
                </button>
                .
              </li>
            </ul>
            {resent ? (
              <p className="text-cyan">
                En ny länk är på väg. Du kan få högst en per {verificationEmailCooldownText}, så
                vänta lite om den inte dyker upp.
              </p>
            ) : (
              <Button type="button" variant="outline" size="sm" onClick={resend}>
                Skicka länken igen
              </Button>
            )}
            {serverError ? (
              <p className="text-destructive" role="alert">
                {serverError}
              </p>
            ) : null}
          </div>
        </div>
      </AuthLayout>
    );
  }

  return (
    <AuthLayout
      title="Bli medlem"
      description="Näthänget har 13-årsgräns."
      footer={
        <span>
          Har du redan ett konto?{" "}
          <Link to="/login" className="text-primary hover:underline">
            Logga in
          </Link>
        </span>
      }
    >
      <form onSubmit={onSubmit} className="space-y-4" noValidate>
        <Field label="Smeknamn" htmlFor="username" error={form.formState.errors.username?.message}>
          <Input id="username" autoComplete="username" {...form.register("username")} />
        </Field>

        <Field
          label="Förnamn (valfritt)"
          htmlFor="firstName"
          error={form.formState.errors.firstName?.message}
          hint="Syns på din profil för andra medlemmar."
        >
          <Input id="firstName" autoComplete="given-name" {...form.register("firstName")} />
        </Field>

        <Field label="E-post" htmlFor="email" error={form.formState.errors.email?.message}>
          <Input id="email" type="email" autoComplete="email" {...form.register("email")} />
        </Field>

        <Field
          label="Födelsedatum"
          htmlFor="birthDate"
          error={form.formState.errors.birthDate?.message}
          hint="Du måste vara minst 13 år."
        >
          <Input id="birthDate" type="date" max={today} {...form.register("birthDate")} />
        </Field>

        <Controller
          control={form.control}
          name="sexAssignedAtBirth"
          render={({ field, fieldState }) => (
            <Field
              label="Kön vid födsel"
              htmlFor="sexAssignedAtBirth"
              error={fieldState.error?.message}
            >
              <SegmentedControl
                id="sexAssignedAtBirth"
                value={field.value}
                onChange={field.onChange}
                options={sexOptions}
              />
            </Field>
          )}
        />

        <Field label="Lösenord" htmlFor="password" error={form.formState.errors.password?.message}>
          <Input
            id="password"
            type="password"
            autoComplete="new-password"
            {...form.register("password")}
          />
        </Field>

        <Field
          label="Bekräfta lösenord"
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

        <Controller
          control={form.control}
          name="acceptTerms"
          render={({ field, fieldState }) => (
            <TermsCheckbox
              checked={field.value}
              onChange={field.onChange}
              onBlur={field.onBlur}
              error={fieldState.error?.message}
            />
          )}
        />

        {serverError ? (
          <p className="text-sm text-destructive" role="alert">
            {serverError}
          </p>
        ) : null}

        <Button type="submit" className="w-full" disabled={form.formState.isSubmitting}>
          {form.formState.isSubmitting ? "Skapar konto…" : "Bli medlem"}
        </Button>
      </form>
    </AuthLayout>
  );
}
