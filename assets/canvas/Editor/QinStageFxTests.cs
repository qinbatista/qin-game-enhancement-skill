using System.Collections;
using QinCanvasKit;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

public sealed class QinStageFxTests
{
    [Test]
    public void BrowserAndUnityMustBothSupportExpandedEffects()
    {
        Assert.IsTrue(QinStageFxRuntime.Eligible(1,8192,30));
        Assert.IsFalse(QinStageFxRuntime.Eligible(0,16384,45));
        Assert.IsFalse(QinStageFxRuntime.Eligible(1,4096,45));
        Assert.IsFalse(QinStageFxRuntime.Eligible(1,8192,20));
    }

    [Test]
    public void WrongSceneAndInvalidBudgetsKeepTheSafeMode()
    {
        GameObject host = new GameObject("FX test");
        try
        {
            var active = host.AddComponent<QinStageFxRuntime>();
            active.Configure(new QinStageMotion {sourceSha = "reef",direction=new ArtDirection()});
            active.UseParticles("test");
            const string good = "{\"schema\":1,\"maxQuads\":640,\"density\":100,\"source\":\"reef\",\"strokes\":[]}";
            Assert.IsFalse(active.TryActivate(good.Replace("reef","unknown")));
            Assert.IsFalse(active.TryActivate(good.Replace("640","6000")));
            Assert.IsFalse(active.TryActivate("broken json"));
            Assert.IsFalse(active.Expanded);
            Assert.AreEqual(25,active.Population(100));
            Assert.IsTrue(active.TryActivate(good));
            Assert.IsTrue(active.Expanded);
            Assert.AreEqual(100,active.Population(100));
            Assert.AreEqual(640,active.MaxQuads);
        }
        finally { Object.DestroyImmediate(host); }
    }

    [Test]
    public void DowngradeRequiresThreeConsecutiveActiveSlowWindows()
    {
        GameObject host = new GameObject("Frame budget");
        try
        {
            var active = host.AddComponent<QinStageFxRuntime>();
            for (int i=0; i<55; ++i) Assert.IsFalse(active.Measure(.1f,true));
            Assert.IsFalse(active.Measure(.1f,false));
            for (int i=0; i<55; ++i) Assert.IsFalse(active.Measure(.1f,true));
            Assert.IsFalse(active.Measure(1,true));
            for (int i=0; i<600; ++i) Assert.IsFalse(active.Measure(.016f,true));
            bool tripped = false;
            for (int i=0; i<70; ++i) tripped |= active.Measure(.1f,true);
            Assert.IsTrue(tripped);
        }
        finally { Object.DestroyImmediate(host); }
    }

    [Test]
    public void SevereForegroundStallsCountButSinglePausesDoNot()
    {
        GameObject host = new GameObject("Foreground");
        try
        {
            var active = host.AddComponent<QinStageFxRuntime>();
            for (int i=0; i<700; ++i)
                Assert.IsFalse(active.Measure(i%120 == 0 ? .42f : .016f,true));
            for (int i=0; i<12; ++i) Assert.IsFalse(active.Measure(.33f,true));
            Assert.IsFalse(active.Measure(.4f,false));
            for (int i=0; i<12; ++i) Assert.IsFalse(active.Measure(.33f,true));
            Assert.IsFalse(active.Measure(2,true));
            bool down = false;
            for (int i=0; i<22; ++i) down |= active.Measure(.33f,true);
            Assert.IsTrue(down);
        }
        finally { Object.DestroyImmediate(host); }
    }

    [Test]
    public void ParticleIdleBudgetPreservesElapsedTimeAndResumesImmediately()
    {
        GameObject host = new GameObject("Decoration");
        try
        {
            var active = host.AddComponent<QinStageFxRuntime>();
            active.UseParticles("test");
            int count = 0;
            float sum = 0;
            for (int i=0; i<120; ++i)
            {
                if (!active.RefreshScenery(1f/60,true,out float delta)) continue;
                count++;
                sum += delta;
            }
            Assert.AreEqual(60,count);
            Assert.AreEqual(2f,sum,.0001f);
            Assert.IsFalse(active.RefreshScenery(.01f,true,out _));
            Assert.IsTrue(active.RefreshScenery(.01f,false,out float step));
            Assert.AreEqual(.02f,step,.0001f);
            Assert.IsTrue(active.RefreshScenery(.32f,true,out _));
        }
        finally { Object.DestroyImmediate(host); }
    }

    [Test]
    public void RepeatedHitchesCountEvenWhenTheMeanExceedsTwentyTwo()
    {
        GameObject host = new GameObject("Hitches");
        try
        {
            var active = host.AddComponent<QinStageFxRuntime>();
            bool down = false;
            for (int i=0; i<300; ++i) down |= active.Measure(i%40 == 0 ? .45f : .016f,true);
            Assert.IsTrue(down);
        }
        finally { Object.DestroyImmediate(host); }
    }

    [Test]
    public void SlowIdleSkipsWorkWithoutDelayingAReel()
    {
        GameObject host = new GameObject("Idle");
        try
        {
            var active = host.AddComponent<QinStageFxRuntime>();
            active.UseParticles("test");
            for (int i=0; i<100; i++) active.RefreshScenery(.04f,true,out _);
            int count = 0;
            for (int i=0; i<50; i++) if (active.RefreshScenery(.04f,true,out _)) count++;
            Assert.That(count,Is.InRange(39,41));
            Assert.IsTrue(active.RefreshScenery(.001f,false,out _));
            for (int i=0; i<260; i++) active.RefreshScenery(1f/60,true,out _);
            count = 0;
            for (int i=0; i<60; i++) if (active.RefreshScenery(1f/60,true,out _)) count++;
            Assert.That(count,Is.InRange(29,31));
        }
        finally { Object.DestroyImmediate(host); }
    }

    [UnityTest]
    public IEnumerator ParticleFeedbackIsPooledClippedAndClears()
    {
        yield return new EnterPlayMode();
        GameObject canvas = new GameObject("Synthetic overlay",typeof(Canvas));
        var runtime = canvas.AddComponent<QinStageFxRuntime>();
        runtime.UseParticles("test");
        QinStageFeedback cue = new QinStageFeedback(canvas.transform,false,true,null);
        cue.Add(QinStageFeedback.Cue.Stop,Vector2.zero);
        cue.Tick(true);
        Canvas.ForceUpdateCanvases();
        ParticleSystem system = canvas.GetComponentInChildren<ParticleSystem>();
        Assert.IsNotNull(system);
        Assert.Greater(system.particleCount,0);
        Assert.IsFalse(system.GetComponent<ParticleSystemRenderer>().enabled);
        Assert.IsFalse(cue.Layer.raycastTarget);
        Assert.Greater(cue.Layer.QuadCount,0);
        for (int i=0; i<20; ++i) cue.Add(QinStageFeedback.Cue.Prize,Vector2.zero);
        cue.Tick(true);
        Canvas.ForceUpdateCanvases();
        Assert.LessOrEqual(system.particleCount,48);
        Assert.LessOrEqual(cue.Layer.QuadCount,96);
        Assert.AreEqual(1,canvas.GetComponentsInChildren<ParticleSystem>().Length);
        cue.Clear();
        Assert.AreEqual(0,system.particleCount);
        Object.Destroy(canvas);
        yield return new ExitPlayMode();
    }
}
