using System;
using System.Text;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.Profiling;

namespace Deadzone.Visuals
{
    /// <summary>One render-budget sample from Unity's profiler (editor / batch; not a mobile GPU capture).</summary>
    public readonly struct GfxRenderSample
    {
        public readonly GraphicsQuality quality;
        public readonly int drawCalls;
        public readonly int setPassCalls;
        public readonly long triangles;
        public readonly float textureMemoryMb;
        public readonly float allocatedMemoryMb;

        public GfxRenderSample(GraphicsQuality quality, int drawCalls, int setPassCalls, long triangles, float textureMemoryMb, float allocatedMemoryMb)
        {
            this.quality = quality;
            this.drawCalls = drawCalls;
            this.setPassCalls = setPassCalls;
            this.triangles = triangles;
            this.textureMemoryMb = textureMemoryMb;
            this.allocatedMemoryMb = allocatedMemoryMb;
        }

        public void AppendLine(StringBuilder sb) =>
            sb.AppendLine($"quality={quality} draws={drawCalls} setpass={setPassCalls} tris={triangles} tex_mb={textureMemoryMb:0.0} alloc_mb={allocatedMemoryMb:0.0}");
    }

    /// <summary>GFX-008: samples Draw Calls / SetPass / triangle counters exposed by the render loop.</summary>
    public sealed class GfxRenderStatsSampler : IDisposable
    {
        private ProfilerRecorder drawCalls;
        private ProfilerRecorder setPassCalls;
        private ProfilerRecorder triangles;
        private bool started;

        public void Begin()
        {
            if (started) return;
            drawCalls = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Draw Calls Count");
            setPassCalls = ProfilerRecorder.StartNew(ProfilerCategory.Render, "SetPass Calls Count");
            triangles = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Triangles Count");
            started = true;
        }

        public GfxRenderSample Sample(GraphicsQuality quality)
        {
            if (!started) Begin();
            float texMb = Texture.currentTextureMemory / (1024f * 1024f);
            float allocMb = Profiler.GetTotalAllocatedMemoryLong() / (1024f * 1024f);
            return new GfxRenderSample(quality,
                drawCalls.Valid ? (int)drawCalls.LastValue : -1,
                setPassCalls.Valid ? (int)setPassCalls.LastValue : -1,
                triangles.Valid ? triangles.LastValue : -1,
                texMb,
                allocMb);
        }

        public void Dispose()
        {
            if (drawCalls.Valid) drawCalls.Dispose();
            if (setPassCalls.Valid) setPassCalls.Dispose();
            if (triangles.Valid) triangles.Dispose();
            started = false;
        }
    }
}