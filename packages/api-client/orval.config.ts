import { defineConfig } from "orval";

// openapi.json skrivs av .NET-testerna (OpenApiTests). Här blir den zod-scheman.
// Kör `pnpm generate:api` i repo-roten – redigera aldrig src/generated för hand.
export default defineConfig({
  nathanget: {
    input: { target: "./openapi.json" },
    output: {
      client: "zod",
      target: "./src/generated/endpoints.ts",
      formatter: "prettier",
      override: {
        header: false,
        zod: { version: 4 },
      },
    },
  },
});
