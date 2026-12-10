using NUnit.Framework;
using TwistedSpace.Editor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace TwistedSpace.Tests
{
    /// <summary>
    /// Guards the "new scenes start without fog" default. Creates scenes, so it runs only in an
    /// isolated batch editor where no user scene can be replaced.
    /// </summary>
    public sealed class NewSceneDefaultsTests
    {
        [SetUp]
        public void RequireBatchEditor()
        {
            if (!Application.isBatchMode)
                Assert.Ignore("Creates new scenes; run it in an isolated batch editor.");
        }

        [Test]
        public void TurnOffFogSwitchesFogOffOnce()
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            RenderSettings.fog = true;
            Assert.That(NewSceneDefaults.TurnOffFog(scene), Is.True);
            Assert.That(RenderSettings.fog, Is.False);
            Assert.That(NewSceneDefaults.TurnOffFog(scene), Is.False, "Already off: nothing to change.");
        }
    }
}
