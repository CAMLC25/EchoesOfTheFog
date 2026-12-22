using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.UIElements;

namespace OddfolkUI
{
    /// <summary>Optional UI-only playback. Never changes a listener, mixer parameter or existing AudioSource.</summary>
    [DefaultExecutionOrder(40)]
    [RequireComponent(typeof(UIDocument))]
    [DisallowMultipleComponent]
    public sealed class OddfolkUISounds : MonoBehaviour
    {
        [SerializeField] private OddfolkUISoundPalette palette;
        [Tooltip("Optional designer profile. A missing profile sound palette keeps the explicit palette above.")]
        [SerializeField] private OddfolkAppearanceProfile appearanceProfile;
        public OddfolkAppearanceProfile AppearanceProfile { get => appearanceProfile; set => appearanceProfile = value; }
        private OddfolkUISoundPalette EffectivePalette
        {
            get
            {
                // An explicit profile is a deliberate owner, even with no sound override.
                // Only inherit the controller profile when no explicit profile is assigned.
                if (appearanceProfile != null) return appearanceProfile.soundPalette != null ? appearanceProfile.soundPalette : palette;
                var inherited = _controller != null ? _controller.AppearanceProfile : null;
                return inherited != null && inherited.soundPalette != null ? inherited.soundPalette : palette;
            }
        }
        [SerializeField] private bool soundsEnabled = true;
        [SerializeField] private bool hoverSounds = true;
        [SerializeField, Range(0f, 1f)] private float volume = 0.55f;
        [Tooltip("Use live Master × Interface settings when an OddfolkUIController is on this object. Disable if your mixer owns these same controls.")]
        [SerializeField] private bool useControllerVolume = true;
        [Tooltip("Optional existing UI mixer group. This component does not change its volume or create a mixer.")]
        [SerializeField] private AudioMixerGroup outputMixerGroup;
        private OddfolkUIController _controller;
        private OddfolkUISoundScope _scope;
        private AudioSource _source;
        private readonly OddfolkUISoundGate _gate = new OddfolkUISoundGate();
        public OddfolkUISoundPalette Palette { get => palette; set => palette = value; }
        public bool SoundsEnabled { get => soundsEnabled; set { soundsEnabled = value; ApplyGain(); if (!value) _source?.Stop(); } }
        public float Volume { get => volume; set { volume = SafeVolume(value); ApplyGain(); } }
        public bool UseControllerVolume { get => useControllerVolume; set { useControllerVolume = value; ApplyGain(); } }
        public AudioMixerGroup OutputMixerGroup { get => outputMixerGroup; set { outputMixerGroup = value; ApplyGain(); } }
        public float EffectiveVolume => _source != null ? _source.volume : 0f;

        private void OnEnable()
        {
            var host = new GameObject("Oddfolk UI feedback audio");
            host.transform.SetParent(transform, false);
            _source = host.AddComponent<AudioSource>();
            _source.playOnAwake = false;
            _source.spatialBlend = 0f;
            _source.ignoreListenerPause = true;
            _source.loop = false;
            _gate.Reset();
            _controller = GetComponent<OddfolkUIController>();
            if (_controller != null)
            {
                _controller.ViewReady += BindDocument;
                _controller.ViewUnavailable += Unbind;
                if (_controller.IsReady) BindDocument();
            }
            else BindDocument();
            ApplyGain();
        }
        private void BindDocument() => BindRoot(GetComponent<UIDocument>().rootVisualElement);
        /// <summary>For your standalone scope, bind its Root instead. Rebinding first disposes this component's old scope.</summary>
        public void BindRoot(VisualElement root)
        {
            Unbind();
            if (!isActiveAndEnabled || root == null) return;
            _scope = new OddfolkUISoundScope(root, PlayCue);
        }
        public void RefreshControls() => _scope?.RefreshControls();
        private void Unbind() { _scope?.Dispose(); _scope = null; _source?.Stop(); }
        private void Update() => ApplyGain();
        private void ApplyGain()
        {
            if (_source == null) return;
            var hasController = _controller != null && _controller.IsReady;
            var gain = useControllerVolume && hasController ? _controller.PreviewGain(OddfolkAudioChannel.Interface) : 1f;
            _source.volume = soundsEnabled ? SafeVolume(volume) * gain : 0f;
            // Only bypass the listener if this same controller explicitly owns its master gain.
            _source.ignoreListenerVolume = useControllerVolume && hasController && _controller.ManagesMasterAudio;
            _source.outputAudioMixerGroup = outputMixerGroup;
        }
        private static float SafeVolume(float value) => float.IsNaN(value) || float.IsInfinity(value) ? 0f : Mathf.Clamp01(value);
        public void PlayCue(OddfolkUISoundCue cue)
        {
            var activePalette = EffectivePalette;
            if (!isActiveAndEnabled || !soundsEnabled || activePalette == null || _source == null) return;
            if (_controller != null && !_controller.IsReady) return;
            if (cue == OddfolkUISoundCue.Hover && (!hoverSounds || _controller != null && _controller.IsAudioPreviewPlaying)) return;
            var clip = activePalette.GetClip(cue);
            if (clip == null) return;
            ApplyGain();
            if (_source.volume <= 0f || !_gate.TryAccept(cue, Time.unscaledTimeAsDouble)) return;
            // One bounded UI voice prevents long custom clips or rapid input accumulating voices.
            _source.Stop();
            _source.clip = clip;
            _source.Play();
        }
        private void OnDisable()
        {
            if (_controller != null)
            {
                _controller.ViewReady -= BindDocument;
                _controller.ViewUnavailable -= Unbind;
            }
            Unbind();
            if (_source != null) Destroy(_source.gameObject);
            _source = null;
            _controller = null;
        }
    }
}
