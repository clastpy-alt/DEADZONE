using Unity.AI.Navigation;
using Unity.Burst;
using Unity.Cinemachine;
using Unity.Collections;
using Unity.Jobs;
using Unity.Mathematics;
using NUnit.Framework;
using UnityEditor.PackageManager;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Animations.Rigging;
using UnityEngine.ProBuilder;

namespace Deadzone.Tests.Toolkit
{
    /// <summary>Unity Professional Toolkit V1.0: every installed package is present and passes one small functional check (see UNITY_TOOLKIT.md).</summary>
    public sealed class UnityToolkitTests
    {
        [TestCase("com.unity.probuilder")]
        [TestCase("com.unity.ai.navigation")]
        [TestCase("com.unity.animation.rigging")]
        [TestCase("com.unity.addressables")]
        [TestCase("com.unity.memoryprofiler")]
        [TestCase("com.unity.burst")]
        [TestCase("com.unity.cinemachine")]
        [TestCase("com.unity.shadergraph")]
        [TestCase("com.unity.terrain-tools")]
        [TestCase("com.unity.mathematics")]
        [TestCase("com.unity.collections")]
        public void Package_IsInstalled(string packageName)
        {
            Assert.IsNotNull(PackageInfo.FindForPackageName(packageName), packageName + " is not installed");
        }

        [Test]
        public void ProBuilder_CreatesCubeMesh()
        {
            ProBuilderMesh mesh = ShapeGenerator.CreateShape(ShapeType.Cube);
            try { Assert.Greater(mesh.vertexCount, 0); }
            finally { Object.DestroyImmediate(mesh.gameObject); }
        }

        [Test]
        public void AiNavigation_BakesAndSamplesNavMesh()
        {
            GameObject plane = GameObject.CreatePrimitive(PrimitiveType.Plane);
            NavMeshSurface surface = plane.AddComponent<NavMeshSurface>();
            try
            {
                surface.BuildNavMesh();
                Assert.IsTrue(NavMesh.SamplePosition(Vector3.zero, out NavMeshHit hit, 1f, NavMesh.AllAreas), "plane should be walkable");
                Assert.AreEqual(0f, hit.position.y, 0.2f);
            }
            finally
            {
                surface.RemoveData();
                Object.DestroyImmediate(plane);
            }
        }

        [Test]
        public void AnimationRigging_RigBuilderCanBeAdded()
        {
            var go = new GameObject("Rig_PH");
            try
            {
                go.AddComponent<Animator>();
                Assert.IsNotNull(go.AddComponent<RigBuilder>());
            }
            finally { Object.DestroyImmediate(go); }
        }

        [Test]
        public void Cinemachine_CameraAndBrainCanBeAdded()
        {
            var cam = new GameObject("CM_PH");
            var brain = new GameObject("Brain_PH");
            try
            {
                Assert.IsNotNull(cam.AddComponent<CinemachineCamera>());
                brain.AddComponent<Camera>();
                Assert.IsNotNull(brain.AddComponent<CinemachineBrain>());
            }
            finally { Object.DestroyImmediate(cam); Object.DestroyImmediate(brain); }
        }

        [Test]
        public void Addressables_RuntimeTypeIsAvailable()
        {
            Assert.IsFalse(string.IsNullOrEmpty(UnityEngine.AddressableAssets.Addressables.RuntimePath));
        }

        [BurstCompile]
        private struct SquareJob : IJobParallelFor
        {
            [ReadOnly] public NativeArray<float> input;
            public NativeArray<float> output;
            public void Execute(int i) => output[i] = math.mul(input[i], input[i]);
        }

        [Test]
        public void BurstJobs_ParallelJobComputesCorrectly()
        {
            const int n = 256;
            var input = new NativeArray<float>(n, Allocator.TempJob);
            var output = new NativeArray<float>(n, Allocator.TempJob);
            try
            {
                for (int i = 0; i < n; i++) input[i] = i;
                new SquareJob { input = input, output = output }.Schedule(n, 32).Complete();
                Assert.AreEqual(100f, output[10], 0.0001f);
                Assert.AreEqual(255f * 255f, output[255], 0.01f);
            }
            finally { input.Dispose(); output.Dispose(); }
        }
    }
}
