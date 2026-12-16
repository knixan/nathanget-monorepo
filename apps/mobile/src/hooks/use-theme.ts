import { Colors } from "@/constants/theme";

/**
 * Appens färger. Det finns bara ett tema, det mörka (#72), så hooken läser inte
 * telefonens ljus/mörker-inställning. Den finns kvar så att komponenterna inte behöver
 * ändras om vi någon gång får fler teman.
 */
export function useTheme() {
  return Colors;
}
