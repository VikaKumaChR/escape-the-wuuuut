using UnityEngine;

namespace DepthLab
{
    /// <summary>
    /// Occasional 3D one-shots (cave drips, birds) placed a few metres around the listener at random intervals, on top
    /// of the looped ambience bed. Runs only while its GameObject is active and the app is not paused.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class AmbientOneShots : MonoBehaviour
    {
        public AudioClip[] clips = new AudioClip[0];
        public Vector2 intervalSeconds = new Vector2(10f, 22f);
        [Range(1f, 15f)] public float distance = 5f;
        [Range(0f, 1f)] public float volume = .35f;

        private AudioSource source;
        private float next;

        private void OnEnable()
        {
            if (source == null)
            {
                source = gameObject.GetComponent<AudioSource>();
                if (source == null) source = gameObject.AddComponent<AudioSource>();
                source.playOnAwake = false;
                source.spatialBlend = 1f;
                source.rolloffMode = AudioRolloffMode.Linear;
                source.minDistance = 2f;
                source.maxDistance = 20f;
                source.dopplerLevel = 0f;
            }
            next = Time.time + Random.Range(intervalSeconds.x * .5f, intervalSeconds.y * .5f);
        }

        private void Update()
        {
            if (clips == null || clips.Length == 0 || Time.time < next) return;
            next = Time.time + Random.Range(intervalSeconds.x, Mathf.Max(intervalSeconds.x, intervalSeconds.y));
            DepthLabApp app = DepthLabApp.Instance;
            if (app != null && app.IsPaused) return;
            Transform listener = app != null && app.headCamera != null ? app.Head : transform;
            Vector2 around = Random.insideUnitCircle.normalized * distance;
            source.transform.position = listener.position + new Vector3(around.x, Random.Range(.5f, 2.5f), around.y);
            float sfx = app != null && app.settings != null ? app.settings.sfx : .7f;
            AudioClip clip = clips[Random.Range(0, clips.Length)];
            if (clip != null) source.PlayOneShot(clip, volume * sfx);
        }
    }
}
