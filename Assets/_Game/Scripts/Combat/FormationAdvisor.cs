using System;
using System.Collections.Generic;

namespace Deadzone.Combat
{
    public enum FormationAdviceKind
    {
        EmptySquad = 0,
        NoHeroes = 1,
        NoFrontline = 2,
        ThinFrontline = 3,
        UnusedCapacity = 4,
        NoSynergy = 5
    }

    public readonly struct FormationAdvice
    {
        public readonly FormationAdviceKind kind;
        /// <summary>ThinFrontline: percent of the troops in the front row. UnusedCapacity: troops that still fit and are in stock.</summary>
        public readonly long number;

        public FormationAdvice(FormationAdviceKind kind, long number = 0) { this.kind = kind; this.number = number; }
    }

    /// <summary>The facts about a squad's position that the advisor needs; plain numbers so the rules can be tested without any service.</summary>
    public readonly struct FormationFacts
    {
        public readonly long frontTroops, backTroops, capacity, spareStock;
        public readonly int heroes, frontHeroes, heroClasses;

        public FormationFacts(long frontTroops, long backTroops, int heroes, int frontHeroes, int heroClasses, long capacity, long spareStock)
        {
            this.frontTroops = frontTroops; this.backTroops = backTroops; this.heroes = heroes; this.frontHeroes = frontHeroes;
            this.heroClasses = heroClasses; this.capacity = capacity; this.spareStock = spareStock;
        }

        public long Troops => frontTroops + backTroops;
    }

    /// <summary>
    /// 04.2.2 position feedback: plain-language hints about the squad's formation, from the same rules the battle uses (the front row is hit first, snipers and
    /// drones ignore it, rows decide who is protected). Hints only: nothing here blocks a squad. Every hint is a verifiable statement about the current squad.
    /// </summary>
    public static class FormationAdvisor
    {
        /// <summary>Below this share of troops in the front row the line is called thin.</summary>
        public const int ThinFrontPercent = 15;
        /// <summary>A squad with fewer troops than this is too small for row advice to mean anything.</summary>
        public const int MinTroopsForRowAdvice = 40;
        /// <summary>The unused-capacity hint only appears when at least this many troops could still be added.</summary>
        public const int MinSpareToMention = 10;

        public static List<FormationAdvice> Analyze(FormationFacts f)
        {
            var advice = new List<FormationAdvice>();
            if (f.heroes == 0 && f.Troops == 0) { advice.Add(new FormationAdvice(FormationAdviceKind.EmptySquad)); return advice; }

            if (f.heroes == 0) advice.Add(new FormationAdvice(FormationAdviceKind.NoHeroes));

            if (f.Troops >= MinTroopsForRowAdvice)
            {
                bool frontCovered = f.frontTroops > 0 || f.frontHeroes > 0;
                if (!frontCovered && f.backTroops > 0) advice.Add(new FormationAdvice(FormationAdviceKind.NoFrontline));
                else if (f.frontTroops > 0 && f.frontTroops * 100 < f.Troops * ThinFrontPercent) advice.Add(new FormationAdvice(FormationAdviceKind.ThinFrontline, f.frontTroops * 100 / f.Troops));
            }

            long room = Math.Max(0, f.capacity - f.Troops);
            long addable = Math.Min(room, f.spareStock);
            if (addable >= MinSpareToMention) advice.Add(new FormationAdvice(FormationAdviceKind.UnusedCapacity, addable));

            if (f.heroes >= 2 && f.heroClasses < 2) advice.Add(new FormationAdvice(FormationAdviceKind.NoSynergy));
            return advice;
        }
    }
}
