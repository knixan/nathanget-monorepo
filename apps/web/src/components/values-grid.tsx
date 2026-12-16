import { HeartHandshake, ShieldCheck, UsersRound, type LucideIcon } from "lucide-react";

import { cn } from "@/lib/utils";
import { MIN_AGE } from "@nathanget/api-client";

interface Value {
  icon?: LucideIcon;
  badge?: string;
  title: string;
}

const values: Value[] = [
  { badge: `${MIN_AGE}+`, title: "Åldersgräns" },
  { icon: ShieldCheck, title: "Trygghet" },
  { icon: HeartHandshake, title: "Respekt" },
  { icon: UsersRound, title: "Gemenskap" },
];

export function ValuesGrid({ className }: { className?: string }) {
  return (
    <ul
      className={cn(
        "grid grid-cols-2 gap-y-6 sm:grid-cols-4 sm:divide-x sm:divide-border",
        className,
      )}
    >
      {values.map((value) => (
        <li key={value.title} className="flex flex-col items-center gap-2 px-2 text-center xl:px-3">
          {value.badge ? (
            <span className="chamfer bg-warning px-3 py-1 font-display text-2xl leading-none font-black text-warning-foreground italic [--cut:8px]">
              {value.badge}
            </span>
          ) : value.icon ? (
            <value.icon
              className="size-9 text-cyan drop-shadow-[0_0_8px_var(--cyan)]"
              strokeWidth={1.75}
              aria-hidden
            />
          ) : null}
          <span className="font-display text-sm font-black tracking-wide text-foreground uppercase">
            {value.title}
          </span>
        </li>
      ))}
    </ul>
  );
}
