import { createFileRoute, redirect } from "@tanstack/react-router";

/** /profil skickar vidare till din egna profil-vy (/profil/<ditt-smeknamn>). */
export const Route = createFileRoute("/_authed/profil/")({
  beforeLoad: ({ context }) => {
    throw redirect({ to: "/profil/$username", params: { username: context.user.username } });
  },
});
