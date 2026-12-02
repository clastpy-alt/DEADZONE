using System.Collections.Generic;
using Deadzone.Core;
using NUnit.Framework;

namespace Deadzone.Tests
{
    public sealed class PerformanceProbeTests
    {
        [Test]
        public void EmptyInput_GivesAnEmptyReport()
        {
            PerformanceReport r = PerformanceReport.FromFrameTimes(new List<float>());
            Assert.AreEqual(0, r.frames);
            Assert.AreEqual(0f, r.averageFps);
        }

        [Test]
        public void SteadySixtyFps_ReportsSixtyAndFlatPercentiles()
        {
            var frames = new List<float>();
            for (int i = 0; i < 600; i++) frames.Add(1000f / 60f);
            PerformanceReport r = PerformanceReport.FromFrameTimes(frames);
            Assert.AreEqual(60f, r.averageFps, 0.01f);
            Assert.AreEqual(10f, r.seconds, 0.01f);
            Assert.AreEqual(r.p50Ms, r.p99Ms, 1e-4f);
            Assert.AreEqual(r.worstMs, r.p99Ms, 1e-4f);
        }

        [Test]
        public void RareSpikesShowInThe99thPercentileAndWorstFrameButNotInTheMedian()
        {
            var frames = new List<float>();
            for (int i = 0; i < 990; i++) frames.Add(16f);
            for (int i = 0; i < 10; i++) frames.Add(100f);
            PerformanceReport r = PerformanceReport.FromFrameTimes(frames);
            Assert.AreEqual(16f, r.p50Ms);
            Assert.AreEqual(16f, r.p95Ms);
            Assert.AreEqual(16f, r.p99Ms, "exactly 1% of frames are spikes: still inside the 99th percentile");
            Assert.AreEqual(100f, r.worstMs);
            Assert.Less(r.averageFps, 1000f / 16f);
        }

        [Test]
        public void QualityArgument_ParsesThePresetNames()
        {
            Assert.IsTrue(PerformanceProbe.TryQuality("low", out Deadzone.Visuals.GraphicsQuality low));
            Assert.AreEqual(Deadzone.Visuals.GraphicsQuality.Low, low);
            Assert.IsTrue(PerformanceProbe.TryQuality("HIGH", out Deadzone.Visuals.GraphicsQuality high));
            Assert.AreEqual(Deadzone.Visuals.GraphicsQuality.High, high);
            Assert.IsFalse(PerformanceProbe.TryQuality("", out _));
            Assert.IsFalse(PerformanceProbe.TryQuality("banana", out _));
        }

        [Test]
        public void ArgumentParsing_FindsValuesAndFlags()
        {
            string[] args = { "game.exe", "-perfprobe", "20", "-perfscene", "Base", "-perfquit" };
            Assert.AreEqual("20", PerformanceProbe.ArgumentValue(args, PerformanceProbe.Argument));
            Assert.AreEqual("Base", PerformanceProbe.ArgumentValue(args, "-perfscene"));
            Assert.IsNull(PerformanceProbe.ArgumentValue(args, "-missing"));
            Assert.IsNull(PerformanceProbe.ArgumentValue(new[] { "-perfprobe" }, "-perfprobe"), "a flag without a value is not a value");
            Assert.IsTrue(PerformanceProbe.HasFlag(args, "-perfquit"));
            Assert.IsFalse(PerformanceProbe.HasFlag(args, "-nothing"));
        }
    }
}
