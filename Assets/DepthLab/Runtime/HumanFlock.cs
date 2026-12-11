using UnityEngine;

namespace DepthLab
{
    /// <summary>A pool of human birds; a random few fly each time the lab is shown.</summary>
    [DisallowMultipleComponent]
    public sealed class HumanFlock : MonoBehaviour
    {
        public HumanBird[] birds = new HumanBird[0];
        [Range(0, 12)] public int count = 4;

        public int Flying { get; private set; }

        private void OnEnable()
        {
            var order = new int[birds.Length];
            for (int i = 0; i < order.Length; i++) order[i] = i;
            for (int i = order.Length - 1; i > 0; i--)
            {
                int j = Random.Range(0, i + 1);
                (order[i], order[j]) = (order[j], order[i]);
            }
            Flying = 0;
            for (int k = 0; k < order.Length; k++)
            {
                HumanBird bird = birds[order[k]];
                if (bird == null) continue;
                bool fly = Flying < count;
                bird.gameObject.SetActive(fly);
                if (fly) Flying++;
            }
        }
    }
}
