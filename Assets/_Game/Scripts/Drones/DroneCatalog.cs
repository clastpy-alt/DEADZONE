using UnityEngine;

namespace Deadzone.Drones
{
    /// <summary>Default combat drone definition for fleet slots (data-driven hook for future variants).</summary>
    public static class DroneCatalog
    {
        private static DroneDefinition defaultDrone;

        public static DroneDefinition Default
        {
            get
            {
                if (defaultDrone != null) return defaultDrone;
                defaultDrone = Resources.Load<DroneDefinition>("Drones/Drone_Combat");
                if (defaultDrone != null) return defaultDrone;
                defaultDrone = ScriptableObject.CreateInstance<DroneDefinition>();
                return defaultDrone;
            }
        }

        /// <summary>Tests can replace the baked-in default without touching Resources.</summary>
        public static void SetDefaultForTests(DroneDefinition definition) => defaultDrone = definition;

        public static void ResetForTests() => defaultDrone = null;
    }
}