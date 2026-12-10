using System.Collections.Generic;
using NUnit.Framework;
using TwistedSpace.Editor;
using UnityEngine;

namespace TwistedSpace.Tests
{
    /// <summary>
    /// Guards which scene the startup hook may throw away: only an unsaved scene that holds
    /// Unity's new-scene objects. Anything else stays for the user to save or discard.
    /// </summary>
    public sealed class OpenPlayableDemoStartupTests
    {
        private readonly List<GameObject> created = new List<GameObject>();

        [TearDown]
        public void DestroyCreatedObjects()
        {
            foreach (GameObject gameObject in created)
                if (gameObject != null)
                    Object.DestroyImmediate(gameObject);
            created.Clear();
        }

        [Test]
        public void UnsavedSceneWithOnlyNewSceneObjectsIsBlank()
        {
            Assert.That(OpenPlayableDemo.IsBlankUntitledScene("", Roots("Main Camera", "Directional Light")), Is.True);
            Assert.That(OpenPlayableDemo.IsBlankUntitledScene("",
                Roots("Main Camera", "Directional Light", "Global Volume")), Is.True);
            Assert.That(OpenPlayableDemo.IsBlankUntitledScene(null, new GameObject[0]), Is.True);
        }

        [Test]
        public void SavedSceneIsNeverBlank()
        {
            Assert.That(OpenPlayableDemo.IsBlankUntitledScene("Assets/Scenes/SampleScene.unity",
                Roots("Main Camera", "Directional Light")), Is.False);
        }

        [Test]
        public void UnsavedSceneWithWorkInItIsKept()
        {
            Assert.That(OpenPlayableDemo.IsBlankUntitledScene("",
                Roots("Main Camera", "Directional Light", "Cube")), Is.False);
            GameObject[] camera = Roots("Main Camera");
            new GameObject("Held Prop").transform.SetParent(camera[0].transform);
            Assert.That(OpenPlayableDemo.IsBlankUntitledScene("", camera), Is.False);
        }

        private GameObject[] Roots(params string[] names)
        {
            GameObject[] roots = new GameObject[names.Length];
            for (int i = 0; i < names.Length; i++)
            {
                roots[i] = new GameObject(names[i]);
                created.Add(roots[i]);
            }
            return roots;
        }
    }
}
