using System.Collections.Generic;
using Deadzone.Core;
using UnityEngine;

namespace Deadzone.Visuals
{
    /// <summary>
    /// GFX-006 TITAN HUNT prototype: a slow, heavy procedural idle (breathing spine, swaying head and arms) for the Stone Golem rig,
    /// which ships without animation clips. It only adds small rotation offsets on top of each bone's rest pose, restores the rest
    /// pose when disabled or when the player reduced motion, and never touches boss values. Not an animation clip.
    /// </summary>
    public sealed class TitanIdleMotion : MonoBehaviour
    {
        public struct Rule
        {
            public string bone;
            public Vector3 amplitude;   // degrees around local x/y/z
            public float phase;
        }

        public static readonly Rule[] Rules =
        {
            new Rule { bone = "spine_01.x", amplitude = new Vector3(1.4f, 0f, 0.5f), phase = 0f },
            new Rule { bone = "spine_02.x", amplitude = new Vector3(1.8f, 0f, 0.7f), phase = 0.3f },
            new Rule { bone = "spine_03.x", amplitude = new Vector3(2.1f, 0f, 0.9f), phase = 0.6f },
            new Rule { bone = "neck.x", amplitude = new Vector3(2.2f, 1.5f, 0f), phase = 1.1f },
            new Rule { bone = "head.x", amplitude = new Vector3(2.0f, 3.0f, 0f), phase = 1.6f },
            new Rule { bone = "shoulder.l", amplitude = new Vector3(0f, 0f, 2.0f), phase = 0.4f },
            new Rule { bone = "shoulder.r", amplitude = new Vector3(0f, 0f, -2.0f), phase = 0.4f },
            new Rule { bone = "arm_stretch.l", amplitude = new Vector3(2.0f, 0f, 2.5f), phase = 0.9f },
            new Rule { bone = "arm_stretch.r", amplitude = new Vector3(2.0f, 0f, -2.5f), phase = 0.9f },
        };

        public const float MaxAngle = 4f;
        [Tooltip("Seconds per breath: long, so the giant reads as heavy.")]
        public float period = 3.4f;

        private readonly List<(Transform bone, Quaternion rest, Rule rule)> bound = new List<(Transform, Quaternion, Rule)>();

        public int BoundBones => bound.Count;

        /// <summary>Rotation offset (degrees) of one rule at a time; bounded by the rule amplitude.</summary>
        public static Vector3 Offset(Rule rule, float time, float period)
        {
            float s = Mathf.Sin(2f * Mathf.PI * time / Mathf.Max(0.1f, period) + rule.phase);
            return rule.amplitude * s;
        }

        private void Awake() => Bind();

        public void Bind()
        {
            bound.Clear();
            var byName = new Dictionary<string, Transform>();
            foreach (Transform t in GetComponentsInChildren<Transform>(true))
                if (!byName.ContainsKey(t.name)) byName.Add(t.name, t);
            foreach (Rule rule in Rules)
                if (byName.TryGetValue(rule.bone, out Transform bone)) bound.Add((bone, bone.localRotation, rule));
        }

        private void LateUpdate()
        {
            if (AccessibilitySettings.ReduceMotion) { RestorePose(); return; }
            Apply(Time.time);
        }

        public void Apply(float time)
        {
            foreach (var (bone, rest, rule) in bound)
                if (bone != null) bone.localRotation = rest * Quaternion.Euler(Offset(rule, time, period));
        }

        public void RestorePose()
        {
            foreach (var (bone, rest, _) in bound)
                if (bone != null) bone.localRotation = rest;
        }

        private void OnDisable() => RestorePose();
    }
}
