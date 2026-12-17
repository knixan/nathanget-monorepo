import { NeonFrame } from "@/components/neon-frame";
import { ValuesGrid } from "@/components/values-grid";

export function AboutSection() {
  return (
    <NeonFrame
      color="pink"
      cut={28}
      // Mobil: allt under varandra. Surfplatta: rubrik och text bredvid varandra, värdena på
      // en egen rad under. Bred skärm (xl): allt på en rad, som i mockupen.
      className="grid items-center gap-6 px-6 py-8 sm:px-10 md:grid-cols-[auto_minmax(0,1fr)] md:gap-x-8 xl:grid-cols-[auto_minmax(0,1fr)_auto] xl:gap-0"
    >
      <h2 className="font-display text-4xl leading-none font-black text-foreground uppercase italic sm:text-5xl xl:pr-8">
        Om <br />
        Näthänget
      </h2>
      <p className="max-w-xl leading-relaxed text-foreground/90 md:border-l md:border-border md:pl-8 xl:border-r xl:px-8">
        Näthänget är mötesplatsen där du kan träffa nya vänner, prata om det du gillar, dela
        intressen och vara en del av en schysst community – utan filter, utan press och utan att
        jaga likes.
      </p>
      <ValuesGrid className="md:col-span-2 md:border-t md:border-border md:pt-6 xl:col-span-1 xl:border-t-0 xl:pt-0" />
    </NeonFrame>
  );
}
