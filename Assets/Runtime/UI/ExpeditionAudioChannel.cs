using UnityEngine;

namespace Evolvir
{
    [RequireComponent(typeof(AudioSource)), DisallowMultipleComponent]
    public sealed class ExpeditionAudioChannel : MonoBehaviour
    {
        public enum Bus { Effects, Music }
        [SerializeField] private Bus bus;
        private AudioSource source;
        private float originalVolume;
        private float gain = 1f;

        internal void SetGain(float value)
        {
            gain = Mathf.Clamp01(value);
            Refresh();
        }

        private void Awake()
        {
            source = GetComponent<AudioSource>();
            originalVolume = source.volume;
        }

        private void OnEnable()
        {
            ExpeditionAudio.VolumesChanged += Refresh;
            Refresh();
        }

        private void OnDisable()
        {
            ExpeditionAudio.VolumesChanged -= Refresh;
            if (source) source.volume = originalVolume;
        }

        public void Select(Bus channel)
        {
            bus = channel;
            if (source && isActiveAndEnabled) Refresh();
        }

        private void Refresh()
        {
            source.volume = originalVolume * gain * (bus == Bus.Music ? ExpeditionAudio.Music : ExpeditionAudio.Effects);
        }
    }
}
