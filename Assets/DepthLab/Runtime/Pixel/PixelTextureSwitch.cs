using System;
using System.Collections.Generic;
using DepthLab.Absurd;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace DepthLab.Pixel
{
    /// <summary>
    /// Runtime texture condition: swaps the authored flat/pixel material pairs on every renderer of this scene.
    /// Runs once on load (and on explicit Apply calls), never per frame.
    /// </summary>
    [DefaultExecutionOrder(-2000)]
    [DisallowMultipleComponent]
    public sealed class PixelTextureSwitch : MonoBehaviour
    {
        [Serializable]
        public struct MaterialPair
        {
            public Material flat;
            public Material pixel;
        }

        public List<MaterialPair> pairs = new List<MaterialPair>();

        public bool IsPixel { get; private set; }

        private void Awake()
        {
            AbsurdConditions.ApplyLaunchOptions();
            Apply(AbsurdConditions.PixelTextures);
        }

        public void Apply(bool pixel)
        {
            IsPixel = pixel;
            var replacements = new Dictionary<Material, Material>();
            foreach (MaterialPair pair in pairs)
            {
                if (pair.flat == null || pair.pixel == null) continue;
                if (pixel) replacements[pair.flat] = pair.pixel;
                else replacements[pair.pixel] = pair.flat;
            }
            if (replacements.Count == 0) return;
            Scene scene = gameObject.scene;
            foreach (Renderer target in FindObjectsByType<Renderer>(FindObjectsInactive.Include))
            {
                if (target.gameObject.scene != scene) continue;
                Material[] materials = target.sharedMaterials;
                bool changed = false;
                for (int i = 0; i < materials.Length; i++)
                {
                    Material current = materials[i];
                    if (current == null || !replacements.TryGetValue(current, out Material replacement)) continue;
                    materials[i] = replacement;
                    changed = true;
                }
                if (changed) target.sharedMaterials = materials;
            }
        }

        public static void ApplyAll(bool pixel)
        {
            foreach (PixelTextureSwitch textureSwitch in FindObjectsByType<PixelTextureSwitch>(FindObjectsInactive.Include))
                textureSwitch.Apply(pixel);
        }
    }
}
