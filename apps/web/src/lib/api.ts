import {
  createRequest,
  type Profile,
  type ProfileInput,
  type PublicProfile,
} from "@nathanget/api-client";

/** Vite proxar /api → backenden (se vite.config.ts), så cookien blir same-origin. */
export const request = createRequest("/api");

export function getMyProfile() {
  return request<Profile>("/me/profile");
}

export function updateMyProfile(input: ProfileInput) {
  return request<Profile>("/me/profile", { method: "PATCH", body: input });
}

export function getUserProfile(username: string) {
  return request<PublicProfile>(`/users/${encodeURIComponent(username)}`);
}
