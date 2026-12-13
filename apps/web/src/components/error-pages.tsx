import { Link, useRouter } from "@tanstack/react-router";

import { AuthLayout } from "@/components/auth-layout";
import { Button } from "@/components/ui/button";

/** Visas för en adress som inte finns. */
export function NotFoundPage() {
  return (
    <AuthLayout
      title="Sidan finns inte"
      description="Adressen är fel, eller så är sidan borttagen."
    >
      <Button asChild className="w-full">
        <Link to="/">Till startsidan</Link>
      </Button>
    </AuthLayout>
  );
}

/** Visas när en sida kraschar eller servern inte svarar. Tekniska detaljer visas aldrig. */
export function ErrorPage() {
  const router = useRouter();
  return (
    <AuthLayout title="Något gick fel" description="Det är inte ditt fel. Försök igen om en stund.">
      <Button className="w-full" onClick={() => router.invalidate()}>
        Försök igen
      </Button>
    </AuthLayout>
  );
}
