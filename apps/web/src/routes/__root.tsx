import { QueryClient } from "@tanstack/react-query";
import { ReactQueryDevtools } from "@tanstack/react-query-devtools";
import { createRootRouteWithContext, Outlet } from "@tanstack/react-router";
import { TanStackRouterDevtools } from "@tanstack/react-router-devtools";

import { MobileTabBar } from "@/components/mobile-tab-bar";
import { SiteFooter } from "@/components/site-footer";
import { SiteHeader } from "@/components/site-header";

interface RouterContext {
  queryClient: QueryClient;
}

export const Route = createRootRouteWithContext<RouterContext>()({
  component: RootLayout,
});

// Näthänget är alltid mörkt: `class="dark"` sitter fast på <html> i index.html (#72).
function RootLayout() {
  return (
    <div className="min-h-screen bg-background text-foreground">
      <SiteHeader />
      <div className="pb-20 lg:pb-0">
        <Outlet />
        <SiteFooter />
      </div>
      <MobileTabBar />
      <TanStackRouterDevtools position="bottom-right" />
      <ReactQueryDevtools buttonPosition="bottom-left" />
    </div>
  );
}
