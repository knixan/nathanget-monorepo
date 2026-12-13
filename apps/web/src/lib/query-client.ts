import { QueryClient } from "@tanstack/react-query";

/** Delas av React-trädet, routerns guards och auth-klienten (som tömmer den vid utloggning). */
export const queryClient = new QueryClient();
