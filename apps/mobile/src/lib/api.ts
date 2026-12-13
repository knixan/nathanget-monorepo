import { createRequest } from "@nathanget/api-client";

import { API_URL } from "@/lib/config";

export function fetchHealth() {
  return createRequest(API_URL, "omit")<{ status: string }>("/health");
}
