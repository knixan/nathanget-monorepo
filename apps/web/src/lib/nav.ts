import {
  BookOpen,
  House,
  MessagesSquare,
  Search,
  SquarePen,
  SquareUserRound,
  Users,
  BottleWine,
  type LucideIcon,
} from "lucide-react";

export interface NavItem {
  label: string;
  to: string;
  icon: LucideIcon;
}

/**
 * Alla sektioner i navigeringen. Sidorna finns inte än – tills de byggs
 * pekar allt utom "Hem" på startsidan. Fotavtryck är borttaget tills vi har
 * bestämt vad det ska vara (#72): ingen får kunna se vem som besökt dem.
 */
export const navItems: NavItem[] = [
  { label: "Hem", to: "/", icon: House },
  { label: "Profil", to: "/profil", icon: SquareUserRound },
  { label: "Flaskpost", to: "/", icon: BottleWine },
  { label: "Gästbok", to: "/", icon: BookOpen },
  { label: "Klotterplanket", to: "/", icon: SquarePen },
  { label: "Torget", to: "/", icon: MessagesSquare },
  { label: "Vänner", to: "/", icon: Users },
  { label: "Sök", to: "/", icon: Search },
];

/** Länkar till sidor som inte finns än pekar på "/" och ska inte markeras som aktiva där. */
export const isBuilt = (item: NavItem) => item.to !== "/" || item.label === "Hem";
