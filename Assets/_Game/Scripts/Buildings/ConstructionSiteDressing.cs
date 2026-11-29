using System.Collections.Generic;
using Deadzone.Core;
using UnityEngine;

namespace Deadzone.Buildings
{
    /// <summary>
    /// Shows construction-site props (pallets, barriers, materials) around a building while it has a running upgrade
    /// job and removes them when the job is cancelled or completes. Purely visual: it reads the existing
    /// BuildingUpgradeService state and never touches levels, costs, durations, saves or the building's colliders.
    /// Props get their colliders stripped so building selection keeps working.
    /// </summary>
    public sealed class ConstructionSiteDressing : MonoBehaviour
    {
        public const string ResourcePath = "ConstructionDressing";
        public const string SiteObjectName = "ConstructionSite_Fab";

        private static ConstructionDressingSet loadedSet;
        private static bool loadAttempted;
        private static bool overrideActive;
        private static ConstructionDressingSet overrideSet;

        private BuildingSelectable owner;
        private GameObject site;

        public bool IsShowing => site != null && site.activeSelf;
        public int PropCount => site != null ? site.transform.childCount : 0;
        public GameObject Site => site;

        public static ConstructionSiteDressing Attach(BuildingSelectable building)
        {
            if (building == null) return null;
            var dressing = building.GetComponent<ConstructionSiteDressing>();
            return dressing != null ? dressing : building.gameObject.AddComponent<ConstructionSiteDressing>();
        }

        /// <summary>Tests inject a set (or null for "no licensed assets installed"); ClearOverrideForTests restores Resources loading.</summary>
        public static void OverrideSetForTests(ConstructionDressingSet set)
        {
            overrideActive = true;
            overrideSet = set;
        }

        public static void ClearOverrideForTests()
        {
            overrideActive = false;
            overrideSet = null;
        }

        private static ConstructionDressingSet ActiveSet
        {
            get
            {
                if (overrideActive) return overrideSet;
                if (!loadAttempted)
                {
                    loadAttempted = true;
                    loadedSet = Resources.Load<ConstructionDressingSet>(ResourcePath);
                }
                return loadedSet;
            }
        }

        private void OnEnable()
        {
            owner = GetComponent<BuildingSelectable>();
            GameEvents.ConstructionChanged += Refresh;
            GameEvents.BuildingChanged += OnBuildingChanged;
            GameEvents.ConstructionCompleted += OnConstructionCompleted;
            Refresh();
        }

        private void OnDisable()
        {
            GameEvents.ConstructionChanged -= Refresh;
            GameEvents.BuildingChanged -= OnBuildingChanged;
            GameEvents.ConstructionCompleted -= OnConstructionCompleted;
        }

        private void OnBuildingChanged(string buildingId)
        {
            if (owner != null && owner.BuildingId == buildingId) Refresh();
        }

        private void OnConstructionCompleted(string buildingId, int newLevel)
        {
            if (owner != null && owner.BuildingId == buildingId) Refresh();
        }

        public void Refresh()
        {
            bool underConstruction = owner != null && Game.IsInitialized && Game.Upgrades != null
                                     && Game.Upgrades.GetJob(owner.BuildingId) != null;
            if (!underConstruction)
            {
                RemoveSite();
                return;
            }
            if (site == null) BuildSite(ActiveSet);
        }

        private void RemoveSite()
        {
            if (site == null) return;
            site.SetActive(false);
            Destroy(site);
            site = null;
        }

        private void BuildSite(ConstructionDressingSet set)
        {
            if (set == null) return; // licensed assets not installed: nothing to show, nothing breaks
            if (!TryGetFootprint(out Bounds footprint)) return;

            List<ConstructionSiteLayout.Placement> placements = ConstructionSiteLayout.Compute(
                footprint.center, new Vector2(footprint.extents.x, footprint.extents.z), footprint.min.y,
                set.perimeterCount, set.materialCount, ConstructionSiteLayout.SeedFor(owner.BuildingId), set.margin);

            site = new GameObject(SiteObjectName);
            site.transform.SetParent(transform, false);
            int perimeterIndex = 0, materialIndex = 0;
            foreach (ConstructionSiteLayout.Placement placement in placements)
            {
                bool isPerimeter = placement.kind == ConstructionSiteLayout.Kind.Perimeter;
                GameObject prefab = isPerimeter ? Pick(set.perimeterProps, perimeterIndex++) : Pick(set.materialProps, materialIndex++);
                if (prefab == null) continue;
                GameObject prop = Instantiate(prefab, placement.position, Quaternion.Euler(0f, placement.yawDegrees, 0f), site.transform);
                // Props keep real-world size even when the building model itself is scaled.
                Vector3 parentScale = site.transform.lossyScale;
                Vector3 wanted = prefab.transform.localScale * set.propScale;
                prop.transform.localScale = new Vector3(wanted.x / NonZero(parentScale.x), wanted.y / NonZero(parentScale.y), wanted.z / NonZero(parentScale.z));
                foreach (Collider collider in prop.GetComponentsInChildren<Collider>(true)) Destroy(collider);
            }
            if (site.transform.childCount == 0)
            {
                Destroy(site); // every prefab reference is missing: show nothing rather than an empty "site"
                site = null;
            }
        }

        private static float NonZero(float v) => Mathf.Abs(v) < 1e-5f ? 1f : v;

        private static GameObject Pick(GameObject[] props, int index)
        {
            if (props == null || props.Length == 0) return null;
            return props[index % props.Length];
        }

        /// <summary>World-space footprint of the building from its own colliders (falls back to its renderers).</summary>
        private bool TryGetFootprint(out Bounds bounds)
        {
            bounds = default;
            bool found = false;
            foreach (Collider collider in GetComponentsInChildren<Collider>())
            {
                if (collider.isTrigger || IsInsideSite(collider.transform)) continue;
                Encapsulate(ref bounds, ref found, collider.bounds);
            }
            if (found) return true;
            foreach (Renderer renderer in GetComponentsInChildren<Renderer>())
            {
                if (IsInsideSite(renderer.transform)) continue;
                Encapsulate(ref bounds, ref found, renderer.bounds);
            }
            return found;
        }

        private bool IsInsideSite(Transform t) => site != null && t.IsChildOf(site.transform);

        private static void Encapsulate(ref Bounds bounds, ref bool found, Bounds next)
        {
            if (!found) { bounds = next; found = true; }
            else bounds.Encapsulate(next);
        }
    }
}
