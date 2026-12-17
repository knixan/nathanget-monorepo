import {
  BookOpen,
  BottleWine,
  Coffee,
  MessagesSquare,
  SquarePen,
  SquareUserRound,
  type LucideIcon,
} from "lucide-react";

import { StickyNote, type NoteColor } from "@/components/sticky-note";
import { isBuilt, navItems } from "@/lib/nav";

interface Feature {
  icon: LucideIcon;
  title: string;
  /** Rubriken på lappen, om den ska skrivas annorlunda än titeln (t.ex. med avstavning). */
  heading?: string;
  description: string;
  color: NoteColor;
}

const features: Feature[] = [
  {
    icon: SquareUserRound,
    title: "Profil",
    description: "Skapa din egen profil och berätta om dig själv.",
    color: "cyan",
  },
  {
    icon: BookOpen,
    title: "Gästbok",
    description: "Läs och skriv i andras gästböcker.",
    color: "pink",
  },
  {
    icon: SquarePen,
    title: "Klotterplanket",
    // Mjukt bindestreck (­): ordet delas bara när lappen är för smal.
    heading: "Klotter­planket",
    description: "Skriv på klotterplanket och läs de senaste inläggen.",
    color: "yellow",
  },
  {
    icon: Coffee,
    title: "Hänget",
    description: "Slå dig ner vid ett bord på kaféet och prata om det du gillar.",
    color: "lavender",
  },
  {
    icon: BottleWine,
    title: "Flaskpost",
    description: "Skriv och läs privata meddelanden från dina vänner.",
    color: "mint",
  },
  {
    icon: MessagesSquare,
    title: "Torget",
    description: "En öppen chatt för alla i ditt län.",
    color: "peach",
  },
];

/** Länken till funktionens sida, om sidan finns. Annars är lappen bara information. */
function linkFor(title: string) {
  const item = navItems.find((nav) => nav.label === title);
  return item && isBuilt(item) && item.to !== "/" ? item.to : undefined;
}

export function FeatureGrid() {
  return (
    // Sex i bredd bara på breda skärmar: på surfplatta blir lapparna annars för smala.
    // Rubriken finns för skärmläsare, så att ordningen blir h1 → h2 → h3 (lapparna).
    <section aria-labelledby="funktioner">
      <h2 id="funktioner" className="sr-only">
        Det här finns på Näthänget
      </h2>
      <ul className="grid grid-cols-2 gap-x-4 gap-y-8 sm:grid-cols-3 sm:gap-x-6 xl:grid-cols-6 xl:gap-x-5">
        {features.map((feature, index) => (
          <li key={feature.title}>
            <StickyNote
              color={feature.color}
              icon={feature.icon}
              title={feature.heading ?? feature.title}
              to={linkFor(feature.title)}
              tilt={index}
            >
              {feature.description}
            </StickyNote>
          </li>
        ))}
      </ul>
    </section>
  );
}
