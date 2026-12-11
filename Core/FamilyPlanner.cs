using System;
using System.Collections.Generic;
using System.Linq;

namespace SandboxStartCustomization.Core
{
    /// <summary>A living family member to create.</summary>
    public sealed class PlannedHero
    {
        public PlannedHero(bool isFemale, int age, bool joinsParty)
        {
            IsFemale = isFemale;
            Age = age;
            JoinsParty = joinsParty;
        }

        public bool IsFemale { get; }

        public int Age { get; }

        /// <summary>True: joins the main party. False: lives at the clan's home settlement.</summary>
        public bool JoinsParty { get; }
    }

    /// <summary>A late parent to create, already dead (D-005).</summary>
    public sealed class PlannedParent
    {
        public PlannedParent(bool isFemale, int bornYearsAgo, int diedYearsAgo)
        {
            IsFemale = isFemale;
            BornYearsAgo = bornYearsAgo;
            DiedYearsAgo = diedYearsAgo;
        }

        public bool IsFemale { get; }

        public int BornYearsAgo { get; }

        public int DiedYearsAgo { get; }
    }

    public sealed class FamilyPlan
    {
        /// <summary>No one to create, so the gear does not matter: <see cref="StartGear.Lord"/> changes nothing.</summary>
        public static readonly FamilyPlan None = new FamilyPlan(StartGear.Lord, null, new PlannedHero[0], new PlannedHero[0], new PlannedParent[0]);

        public FamilyPlan(StartGear gear, PlannedHero spouse, IReadOnlyList<PlannedHero> children, IReadOnlyList<PlannedHero> siblings, IReadOnlyList<PlannedParent> parents)
        {
            Gear = gear;
            Spouse = spouse;
            Children = children;
            Siblings = siblings;
            Parents = parents;
        }

        /// <summary>The gear of the start type, which every created relative follows (D-013).</summary>
        public StartGear Gear { get; }

        /// <summary>The spouse to create, or null.</summary>
        public PlannedHero Spouse { get; }

        /// <summary>Children of the player and the spouse, oldest first.</summary>
        public IReadOnlyList<PlannedHero> Children { get; }

        /// <summary>Siblings, oldest first. They share the player's parents.</summary>
        public IReadOnlyList<PlannedHero> Siblings { get; }

        /// <summary>Two late parents (father, then mother), or none when there are no siblings or the player already has parents.</summary>
        public IReadOnlyList<PlannedParent> Parents { get; }

        public bool IsEmpty => Spouse == null && Children.Count == 0 && Siblings.Count == 0 && Parents.Count == 0;
    }

    /// <summary>
    /// Spouse, children, siblings and late parents (docs/design.md, D-005).
    /// The spouse is 0 to 5 years older than the player. Children are 1 to (younger parent - coming of age) years old.
    /// Siblings are within 10 years of the player. Parents are old enough for every child and died after the youngest was born.
    /// </summary>
    public static class FamilyPlanner
    {
        public const int MaxSpouseAgeGap = 5;
        public const int MaxSiblingAgeGap = 10;

        /// <summary>A parent's age at the birth of the oldest child is coming of age plus 0 to this many years.</summary>
        public const int MaxParentAgeGapAboveComingOfAge = 12;

        public static FamilyPlan Plan(StartGear gear, bool spouse, int children, int siblings, PlayerInfo player, SeededRandom random, StartReport report)
        {
            PlannedHero plannedSpouse = null;
            var plannedChildren = new List<PlannedHero>();
            if (spouse && player.HasSpouse)
            {
                report.Add(TextIds.ReportSpouseExists);
            }
            else if (spouse)
            {
                int spouseAge = Math.Max(player.Age + random.Next(0, MaxSpouseAgeGap), player.ComingOfAge);
                plannedSpouse = new PlannedHero(!player.IsFemale, spouseAge, true);
                plannedChildren = PlanChildren(children, Math.Min(player.Age, spouseAge), player, random, report);
            }

            List<PlannedHero> plannedSiblings = Enumerable.Range(0, siblings)
                .Select(_ =>
                {
                    int age = Math.Max(1, player.Age + random.Next(-MaxSiblingAgeGap, MaxSiblingAgeGap));
                    return new PlannedHero(random.NextBool(), age, age >= player.ComingOfAge);
                })
                .OrderByDescending(sibling => sibling.Age)
                .ToList();

            var parents = new List<PlannedParent>();
            if (plannedSiblings.Count > 0 && !player.HasParents)
            {
                int youngest = Math.Min(player.Age, plannedSiblings.Min(sibling => sibling.Age));
                int oldest = Math.Max(player.Age, plannedSiblings.Max(sibling => sibling.Age));
                parents.Add(PlanParent(false, youngest, oldest, player.ComingOfAge, random));
                parents.Add(PlanParent(true, youngest, oldest, player.ComingOfAge, random));
            }

            var plan = new FamilyPlan(gear, plannedSpouse, plannedChildren, plannedSiblings, parents);
            return plan.IsEmpty ? FamilyPlan.None : plan;
        }

        private static List<PlannedHero> PlanChildren(int count, int youngerParentAge, PlayerInfo player, SeededRandom random, StartReport report)
        {
            if (count == 0)
            {
                return new List<PlannedHero>();
            }

            int maxAge = youngerParentAge - player.ComingOfAge;
            if (maxAge < 1)
            {
                report.Add(TextIds.ReportChildrenTooYoung, TextArg.Of("AGE", player.ComingOfAge + 1));
                return new List<PlannedHero>();
            }

            return Enumerable.Range(0, count)
                .Select(_ => new PlannedHero(random.NextBool(), random.Next(1, maxAge), false))
                .OrderByDescending(child => child.Age)
                .ToList();
        }

        private static PlannedParent PlanParent(bool isFemale, int youngestChildAge, int oldestChildAge, int comingOfAge, SeededRandom random)
        {
            int diedYearsAgo = random.Next(1, youngestChildAge);
            int bornYearsAgo = oldestChildAge + comingOfAge + random.Next(0, MaxParentAgeGapAboveComingOfAge);
            return new PlannedParent(isFemale, bornYearsAgo, diedYearsAgo);
        }
    }
}
