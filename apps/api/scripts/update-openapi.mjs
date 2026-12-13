// Skriver packages/api-client/openapi.json från C#-koden. Det är testet i OpenApiTests.cs
// som skriver filen när UPDATE_OPENAPI=1 (utan variabeln jämför det bara).
// Ett node-skript så att miljövariabeln går att sätta likadant i Windows, macOS och Linux.
import { spawnSync } from "node:child_process";

const { status } = spawnSync(
  "dotnet",
  [
    "test",
    "--project",
    "Nathanget.Tests",
    "--filter-method",
    "*Incheckat_OpenApi_dokument_stämmer_med_koden",
  ],
  { stdio: "inherit", env: { ...process.env, UPDATE_OPENAPI: "1" } },
);
process.exit(status ?? 1);
