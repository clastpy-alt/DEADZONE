using System.Collections.Generic;

namespace Deadzone.Buildings
{
    /// <summary>
    /// PHASE 05.5: what a Headquarters upgrade needs. Target level 1-3 needs nothing; 4-9 need the Steel Factory plus a rotating second
    /// building; 10-35 need the Research Laboratory plus a rotating second building. Required buildings must be one level below the target
    /// Headquarters level. Only functional buildings are ever chosen, so progress can never wait for a building that does not exist.
    /// The rules are applied on top of the level data (nothing in saved data or assets changes), so existing saves keep working.
    /// </summary>
    public static class HeadquartersRules
    {
        public const int FirstSteelLevel = 4;
        public const int FirstLabLevel = 10;

        private static readonly BuildingType[] EarlySecond = { BuildingType.Barracks, BuildingType.FoodFarm, BuildingType.Warehouse, BuildingType.MilitaryHospital };
        private static readonly BuildingType[] LateSecond = { BuildingType.Barracks, BuildingType.MilitaryHospital, BuildingType.FoodFarm, BuildingType.SteelFactory, BuildingType.Warehouse };

        public static BuildingType? MainBuilding(int targetLevel)
        {
            if (targetLevel >= FirstLabLevel) return BuildingType.ResearchLaboratory;
            if (targetLevel >= FirstSteelLevel) return BuildingType.SteelFactory;
            return null;
        }

        public static BuildingType? SecondBuilding(int targetLevel)
        {
            if (targetLevel >= FirstLabLevel) return LateSecond[(targetLevel - FirstLabLevel) % LateSecond.Length];
            if (targetLevel >= FirstSteelLevel) return EarlySecond[(targetLevel - FirstSteelLevel) % EarlySecond.Length];
            return null;
        }

        /// <summary>The extra requirements of upgrading the Headquarters to 'targetLevel'. Buildings that are not functional in the database are skipped.</summary>
        public static List<BuildingRequirement> For(BuildingDatabase database, int targetLevel)
        {
            var list = new List<BuildingRequirement>();
            if (database == null) return list;
            Add(list, database, MainBuilding(targetLevel), targetLevel - 1);
            Add(list, database, SecondBuilding(targetLevel), targetLevel - 1);
            return list;
        }

        private static void Add(List<BuildingRequirement> list, BuildingDatabase database, BuildingType? type, int level)
        {
            if (type == null) return;
            foreach (BuildingDefinition definition in database.definitions)
            {
                if (definition == null || definition.type != type.Value || !definition.IsFunctional) continue;
                if (list.Exists(r => r.buildingId == definition.buildingId)) return;
                list.Add(new BuildingRequirement(definition.buildingId, level));
                return;
            }
        }
    }
}
