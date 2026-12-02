using System.Collections.Generic;
using Deadzone.Core;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Deadzone.Visuals
{
    /// <summary>
    /// 7.txt §20: original Blender dressing props (crate, barrel, sandbags, generator, antenna,
    /// ammo box, fuel pump, workbench) placed in the Base scene. Visual only: no colliders, no
    /// interaction, no effect on building selection or saves. Loaded from Resources so a clean
    /// checkout without the models simply shows nothing.
    /// </summary>
    public sealed class BasePropDressing : MonoBehaviour
    {
        public const string RootName = "[BaseProps]";

        public static BasePropDressing Instance { get; private set; }
        public int PropCount { get; private set; }
        public bool HasModel { get; private set; }

        private readonly List<GameObject> props = new List<GameObject>();

        private readonly struct Placement
        {
            public readonly string Name;
            public readonly Vector3 Position;
            public readonly float Yaw;
            public readonly float Scale;
            public Placement(string name, Vector3 position, float yaw = 0f, float scale = 1f)
            {
                Name = name; Position = position; Yaw = yaw; Scale = scale;
            }
        }

        private static readonly Placement[] Layout =
        {
            new Placement("Crate", new Vector3(-4.2f, 0f, 9.4f), 14f, 1.4f),
            new Placement("Crate", new Vector3(-3.4f, 0f, 8.9f), -8f, 1.3f),
            new Placement("AmmoBox", new Vector3(-4.1f, 0f, 8.2f), 22f, 1.35f),
            new Placement("Barrel", new Vector3(3.6f, 0f, 9.2f), 0f, 1.3f),
            new Placement("Barrel", new Vector3(4.35f, 0f, 9.75f), 0f, 1.2f),
            new Placement("Sandbags", new Vector3(-0.6f, 0f, 7.4f), 18f, 1.3f),
            new Placement("Generator", new Vector3(4.8f, 0f, 10.6f), -12f, 1.2f),
            new Placement("Antenna", new Vector3(-7.6f, 0f, 10.2f), 6f, 1.05f),
            new Placement("FuelPump", new Vector3(-7.8f, 0f, -4.5f), 90f, 1.2f),
            new Placement("Bench", new Vector3(6.4f, 0f, 0.5f), 0f, 1.1f)
        };

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Hook()
        {
            if (!Application.isPlaying) return;
            SceneManager.sceneLoaded -= OnAnySceneLoaded;
            SceneManager.sceneLoaded += OnAnySceneLoaded;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Instance = null;
            SceneManager.sceneLoaded -= OnAnySceneLoaded;
        }

        private static void OnAnySceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (scene.name != SceneNames.Base || Instance != null) return;
            var go = new GameObject(RootName);
            Instance = go.AddComponent<BasePropDressing>();
            Instance.Build();
        }

        private void Build()
        {
            GameObject source = BasePropsArt.LoadModel();
            if (source == null)
            {
                Debug.Log("[DEADZONE] Base prop models not installed; the placeholder environment stays as is.");
                return;
            }
            HasModel = true;
            GameObject donor = Instantiate(source);
            donor.name = "BasePropsDonor";
            Material material = BasePropsArt.Material();
            foreach (Renderer renderer in donor.GetComponentsInChildren<Renderer>(true))
            {
                if (material != null) renderer.sharedMaterial = material;
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                renderer.receiveShadows = false;
            }
            foreach (Placement placement in Layout)
            {
                Transform part = BasePropsArt.FindPart(donor.transform, placement.Name);
                GameObject clone = BasePropsArt.Clone(transform, part, "BaseProp_" + placement.Name,
                    placement.Position, placement.Yaw, placement.Scale, material);
                if (clone == null) continue;
                props.Add(clone);
                PropCount++;
            }
            Destroy(donor);
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }
    }
}
