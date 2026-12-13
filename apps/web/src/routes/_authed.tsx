import { createFileRoute, Outlet, redirect } from "@tanstack/react-router";

import { sessionQuery } from "@/lib/auth-client";

/**
 * Layoutroute för sidor som kräver inloggning. Alla routes under `_authed/`
 * ärver guarden nedan – ingen per-sida-kontroll behövs. Guarden är för användarens
 * skull; det är servern som skyddar datan.
 */
export const Route = createFileRoute("/_authed")({
  beforeLoad: async ({ context, location }) => {
    const user = await context.queryClient.fetchQuery(sessionQuery);
    if (!user) {
      throw redirect({ to: "/login", search: { redirect: location.href } });
    }
    return { user };
  },
  component: AuthedLayout,
});

function AuthedLayout() {
  return <Outlet />;
}
