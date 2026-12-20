using System.Collections.Generic;
using System.Reflection;
using RimWorld;
using Verse;

namespace ProgressionLESSFurniture
{
    [StaticConstructorOnStartup]
    public static class ResearchPrerequisiteOverride
    {
        static ResearchPrerequisiteOverride()
        {
            LongEventHandler.ExecuteWhenFinished(Apply);
        }

        private static void Apply()
        {
            SetPrerequisites("RB_GlassWall", "Ferny_WindowWall", "Smithing");
            SetPrerequisites("RB_ReinforcedGlassWall", "Ferny_WindowWall", "Smithing");
            SetPrerequisites("RB_ClerestoryWall", "Ferny_WindowWall", "Smithing");
            SetPrerequisites("RB_ReinforcedClerestoryWall", "Ferny_WindowWall", "Smithing");
            SetPrerequisites("VFE_LongPlantPot", "Ferny_PlantPots");
            SetPrerequisites("Table_Counter", "ComplexFurniture", "Ferny_Tables");
            SetPrerequisites("Crib", "Ferny_Crib", "Ferny_RoughCrib");
            AddToDropdown("Ferny_Column", "ksFloor_WoodPlank", "ksFloor_WoodParquet");
            AddToFloors("Smithing", "Ferny_WindowWall", keepOld: true);
            AddToFloors("VFET_Construction", "Ferny_Column", keepOld: false);
            SetRoyalBeds();
            ClearUnlockCaches();
        }

        // Every floor that needs the old project also needs the new one, or needs it instead when keepOld is false
        private static void AddToFloors(string oldProject, string newProject, bool keepOld)
        {
            ResearchProjectDef oldDef = DefDatabase<ResearchProjectDef>.GetNamedSilentFail(oldProject);
            ResearchProjectDef newDef = DefDatabase<ResearchProjectDef>.GetNamedSilentFail(newProject);
            if (oldDef == null || newDef == null)
            {
                return;
            }

            foreach (TerrainDef terrain in DefDatabase<TerrainDef>.AllDefsListForReading)
            {
                // Justice For Flagstone tags its jade flagstone FineFloor rather than Floor
                if (!(terrain.IsFloor || terrain.defName == "JfF_FlagstoneJade") || terrain.researchPrerequisites == null || !terrain.researchPrerequisites.Contains(oldDef))
                {
                    continue;
                }

                // A copy, as generated material variants can share one list
                var prerequisites = new List<ResearchProjectDef>(terrain.researchPrerequisites);
                if (!keepOld)
                {
                    prerequisites.RemoveAll(project => project == oldDef);
                }

                if (!prerequisites.Contains(newDef))
                {
                    prerequisites.Add(newDef);
                }

                terrain.researchPrerequisites = prerequisites;
            }
        }

        // Royal furniture is the only research for royal beds, generated guest variants included (VE Furniture)
        private static void SetRoyalBeds()
        {
            ResearchProjectDef royal = DefDatabase<ResearchProjectDef>.GetNamedSilentFail("MF_RoyalFurniture");
            if (royal == null)
            {
                return;
            }

            SetPrerequisites("RoyalBed", "MF_RoyalFurniture");
            SetPrerequisites("Bed_Kingsize", "MF_RoyalFurniture");
            SetPrerequisites("DankPyon_RoyalTudorBed", "MF_RoyalFurniture");
            foreach (ThingDef thing in DefDatabase<ThingDef>.AllDefsListForReading)
            {
                if (thing.IsBed && thing.researchPrerequisites != null && thing.researchPrerequisites.Contains(royal))
                {
                    thing.researchPrerequisites = new List<ResearchProjectDef> { royal };
                }
            }
        }

        // Unlock lists read before the changes above would still show the old research
        private static void ClearUnlockCaches()
        {
            FieldInfo unlockedDefs = typeof(ResearchProjectDef).GetField("cachedUnlockedDefs", BindingFlags.Instance | BindingFlags.NonPublic);
            FieldInfo hyperlinks = typeof(ResearchProjectDef).GetField("cachedHyperlinks", BindingFlags.Instance | BindingFlags.NonPublic);
            foreach (ResearchProjectDef project in DefDatabase<ResearchProjectDef>.AllDefsListForReading)
            {
                unlockedDefs?.SetValue(project, null);
                hyperlinks?.SetValue(project, null);
            }
        }

        // Adds the project to every terrain in the given designator dropdowns (Flooring Floors' material variants), after all patches have run
        private static void AddToDropdown(string project, params string[] dropdowns)
        {
            ResearchProjectDef projectDef = DefDatabase<ResearchProjectDef>.GetNamedSilentFail(project);
            if (projectDef == null)
            {
                return;
            }

            foreach (TerrainDef terrain in DefDatabase<TerrainDef>.AllDefsListForReading)
            {
                if (terrain.designatorDropdown == null || System.Array.IndexOf(dropdowns, terrain.designatorDropdown.defName) < 0)
                {
                    continue;
                }

                terrain.researchPrerequisites ??= new List<ResearchProjectDef>();
                if (!terrain.researchPrerequisites.Contains(projectDef))
                {
                    terrain.researchPrerequisites.Add(projectDef);
                }
            }
        }

        // Replaces the building's research with the given projects; skipped if the building or first project is missing, later projects only when loaded
        private static void SetPrerequisites(string defName, string project, params string[] extras)
        {
            ThingDef thingDef = DefDatabase<ThingDef>.GetNamedSilentFail(defName);
            ResearchProjectDef main = DefDatabase<ResearchProjectDef>.GetNamedSilentFail(project);
            if (thingDef == null || main == null)
            {
                return;
            }

            var prerequisites = new List<ResearchProjectDef> { main };
            foreach (string extra in extras)
            {
                ResearchProjectDef extraDef = DefDatabase<ResearchProjectDef>.GetNamedSilentFail(extra);
                if (extraDef != null && !prerequisites.Contains(extraDef))
                {
                    prerequisites.Add(extraDef);
                }
            }

            thingDef.researchPrerequisites = prerequisites;
        }
    }
}
