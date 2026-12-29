using System;
using System.Collections.Generic;
using BuyuClient.Platform;
using UnityEngine;
using UnityEngine.Audio;

namespace BuyuClient.Audio
{
    /// <summary>
    /// Zero-dependency 5-platform procedural Daoist pentatonic audio & mobile
    /// haptics engine (PC + Android + iOS + WebGL + WeChat Mini-Game).
    /// Persists Music / SFX / Vibration / SoftVisual toggles and dB-mapped
    /// Master / Music / SFX volumes via PlayerPrefs without requiring external packs.
    /// </summary>
    public sealed class BuyuAudioEngine : MonoBehaviour
    {
        private const string PrefMusic = "buyu_music_on";
        private const string PrefSfx = "buyu_sfx_on";
        private const string PrefVibrate = "buyu_vibrate_on";
        private const string PrefMasterVol = "buyu_master_vol";
        private const string PrefMusicVol = "buyu_music_vol";
        private const string PrefSfxVol = "buyu_sfx_vol";
        private const string PrefReduceFlashShake = "buyu_reduce_flash_shake";
        private const int SampleRate = 22050;

        public static BuyuAudioEngine Instance { get; private set; }

        public bool MusicEnabled
        {
            get => _musicOn;
            set
            {
                _musicOn = value;
                PlayerPrefs.SetInt(PrefMusic, value ? 1 : 0);
                PlayerPrefs.Save();
                if (_bgmSource != null)
                {
                    if (value && !_bgmSource.isPlaying && _bgmClip != null) _bgmSource.Play();
                    else if (!value && _bgmSource.isPlaying) _bgmSource.Stop();
                }
            }
        }

        public bool SfxEnabled
        {
            get => _sfxOn;
            set
            {
                _sfxOn = value;
                PlayerPrefs.SetInt(PrefSfx, value ? 1 : 0);
                PlayerPrefs.Save();
            }
        }

        public bool VibrationEnabled
        {
            get => _vibrateOn;
            set
            {
                _vibrateOn = value;
                PlayerPrefs.SetInt(PrefVibrate, value ? 1 : 0);
                PlayerPrefs.Save();
            }
        }

        public float MasterVolume
        {
            get => _masterVol;
            set
            {
                _masterVol = Mathf.Clamp01(value);
                PlayerPrefs.SetFloat(PrefMasterVol, _masterVol);
                PlayerPrefs.Save();
                ApplyBgmVolume();
            }
        }

        public float MusicVolume
        {
            get => _musicVol;
            set
            {
                _musicVol = Mathf.Clamp01(value);
                PlayerPrefs.SetFloat(PrefMusicVol, _musicVol);
                PlayerPrefs.Save();
                ApplyBgmVolume();
            }
        }

        public float SfxVolume
        {
            get => _sfxVol;
            set
            {
                _sfxVol = Mathf.Clamp01(value);
                PlayerPrefs.SetFloat(PrefSfxVol, _sfxVol);
                PlayerPrefs.Save();
            }
        }

        public bool ReduceFlashAndShake
        {
            get => _reduceFlashShake;
            set
            {
                _reduceFlashShake = value;
                PlayerPrefs.SetInt(PrefReduceFlashShake, value ? 1 : 0);
                PlayerPrefs.Save();
            }
        }

        private bool _musicOn = true;
        private bool _sfxOn = true;
        private bool _vibrateOn = true;
        private float _masterVol = 1f;
        private float _musicVol = 1f;
        private float _sfxVol = 1f;
        private bool _reduceFlashShake;

        private AudioSource _sfxSource;
        private AudioSource _coinSfxSource;
        private AudioSource _uiSource;
        private AudioSource _bgmSource;
        private readonly Dictionary<AudioClip, float> _lastPlayTimes = new();

        [Header("Optional AudioMixer Routing (assign in Editor via Window -> Audio -> Audio Mixer)")]
        public AudioMixerGroup BgmMixerGroup;
        public AudioMixerGroup SfxMixerGroup;
        public AudioMixerGroup UiMixerGroup;

        private float _bgmDuckFactor = 1f;
        private float _bgmDuckHoldTimer;

        private AudioClip _bgmClip;
        private AudioClip _shootClip;
        private AudioClip _coinClip;
        private AudioClip _jackpotClip;
        private AudioClip _thunderClip;
        private AudioClip _shockwaveClip;
        private AudioClip _freezeClip;
        private AudioClip _bossAttackClip;
        private AudioClip _guardCounterClip;
        private AudioClip _clickClip;
        private AudioClip _exposeBreakClip;
        private AudioClip _fireworkClip;
        private AudioClip _guzhengCoinClip;
        private AudioClip _laserClip;
        private AudioClip _vortexClip;
        private AudioClip _eggCrackClip;

        /// <summary>Cosmetic 0-stat audio pack switch (enabled when player equips/trials cos_sfx_guzheng_gold).</summary>
        public bool UseFestiveGuzhengSfx { get; set; }

        private void Awake()
        {
            Instance = this;
            _musicOn = PlayerPrefs.GetInt(PrefMusic, 1) != 0;
            _sfxOn = PlayerPrefs.GetInt(PrefSfx, 1) != 0;
            _vibrateOn = PlayerPrefs.GetInt(PrefVibrate, 1) != 0;
            _masterVol = Mathf.Clamp01(PlayerPrefs.GetFloat(PrefMasterVol, 1f));
            _musicVol = Mathf.Clamp01(PlayerPrefs.GetFloat(PrefMusicVol, 1f));
            _sfxVol = Mathf.Clamp01(PlayerPrefs.GetFloat(PrefSfxVol, 1f));
            _reduceFlashShake = PlayerPrefs.GetInt(PrefReduceFlashShake, 0) != 0;

            _sfxSource = gameObject.AddComponent<AudioSource>();
            _sfxSource.playOnAwake = false;
            _sfxSource.spatialBlend = 0f;
            if (SfxMixerGroup != null) _sfxSource.outputAudioMixerGroup = SfxMixerGroup;

            _coinSfxSource = gameObject.AddComponent<AudioSource>();
            _coinSfxSource.playOnAwake = false;
            _coinSfxSource.spatialBlend = 0f;
            if (SfxMixerGroup != null) _coinSfxSource.outputAudioMixerGroup = SfxMixerGroup;

            _uiSource = gameObject.AddComponent<AudioSource>();
            _uiSource.playOnAwake = false;
            _uiSource.spatialBlend = 0f;
            if (UiMixerGroup != null) _uiSource.outputAudioMixerGroup = UiMixerGroup;

            _bgmSource = gameObject.AddComponent<AudioSource>();
            _bgmSource.playOnAwake = false;
            _bgmSource.loop = true;
            _bgmSource.spatialBlend = 0f;
            if (BgmMixerGroup != null) _bgmSource.outputAudioMixerGroup = BgmMixerGroup;
            ApplyBgmVolume();

            BuildProceduralClips();
            _bgmSource.clip = _bgmClip;
            if (_musicOn) _bgmSource.Play();
        }

        private void Update()
        {
            // Smooth -8.4 dB BGM Ducking recovery after Boss / Jackpot / Super-Weapon bursts
            if (_bgmDuckHoldTimer > 0f)
            {
                _bgmDuckHoldTimer = Mathf.Max(0f, _bgmDuckHoldTimer - Time.unscaledDeltaTime);
                _bgmDuckFactor = Mathf.MoveTowards(_bgmDuckFactor, 0.38f, Time.unscaledDeltaTime * 7.5f);
                ApplyBgmVolume();
            }
            else if (_bgmDuckFactor < 0.999f)
            {
                _bgmDuckFactor = Mathf.MoveTowards(_bgmDuckFactor, 1f, Time.unscaledDeltaTime * 1.4f);
                ApplyBgmVolume();
            }
        }

        public void TriggerBgmDuck(float holdSec = 0.65f)
        {
            _bgmDuckHoldTimer = Mathf.Max(_bgmDuckHoldTimer, holdSec);
        }

        private static float PerceptualGain(float linear) => linear <= 0.001f ? 0f : linear * linear;

        private void ApplyBgmVolume()
        {
            if (_bgmSource != null)
                _bgmSource.volume = 0.22f * _bgmDuckFactor * PerceptualGain(_masterVol) * PerceptualGain(_musicVol);
        }

        public void PlayUiClick()
        {
            if (!_sfxOn || _uiSource == null || _clickClip == null || !CanPlayClip(_clickClip, 0.025f)) return;
            float scale = PerceptualGain(_masterVol) * PerceptualGain(_sfxVol);
            if (scale > 0.001f)
            {
                _uiSource.pitch = UnityEngine.Random.Range(0.97f, 1.03f);
                _uiSource.PlayOneShot(_clickClip, 0.35f * scale);
            }
        }

        public void PlayShoot() => PlaySfx(_shootClip, 0.28f, 0.04f, randomizePitch: true);
        public void PlayCoin(int combo = 0)
        {
            if (!_sfxOn || _coinSfxSource == null) return;
            var clip = UseFestiveGuzhengSfx && _guzhengCoinClip != null ? _guzhengCoinClip : _coinClip;
            if (clip == null || !CanPlayClip(clip, 0.045f)) return;
            // Dedicated source keeps pitch escalation from mutating simultaneous SFX
            _coinSfxSource.pitch = Mathf.Clamp(1f + Mathf.Min(combo, 10) * 0.035f, 1f, 1.38f);
            float scale = PerceptualGain(_masterVol) * PerceptualGain(_sfxVol);
            if (scale > 0.001f)
                _coinSfxSource.PlayOneShot(clip, 0.44f * scale);
        }
        public void PlayFreeze()        => PlaySfx(_freezeClip, 0.50f);
        public void PlayGuardCounter()  => PlaySfx(_guardCounterClip, 0.65f);
        public void PlayExposeBreak()
        {
            PlaySfx(_exposeBreakClip, 0.68f);
            TriggerHaptic();
        }
        public void PlayCelebrationFireworks()
        {
            PlaySfx(_fireworkClip, 0.72f);
            TriggerHaptic();
        }

        public void PlayJackpot()
        {
            TriggerBgmDuck(0.95f);
            PlaySfx(_jackpotClip, 0.65f);
            TriggerHaptic();
        }

        public void PlayDragonLaser()
        {
            TriggerBgmDuck(0.90f);
            PlaySfx(_laserClip, 0.72f);
            TriggerHaptic();
        }

        public void PlayVortexPull()
        {
            TriggerBgmDuck(0.85f);
            PlaySfx(_vortexClip, 0.68f);
            TriggerHaptic();
        }

        public void PlayEggCrack()
        {
            TriggerBgmDuck(0.55f);
            PlaySfx(_eggCrackClip, 0.64f);
            TriggerHaptic();
        }

        public void PlayChainLightning()
        {
            PlaySfx(_thunderClip, 0.62f, randomizePitch: true);
            TriggerHaptic();
        }

        public void PlayShockwave()
        {
            TriggerBgmDuck(0.65f);
            PlaySfx(_shockwaveClip, 0.65f);
            TriggerHaptic();
        }

        public void PlayBossAttack()
        {
            TriggerBgmDuck(1.05f);
            PlaySfx(_bossAttackClip, 0.70f);
            TriggerHaptic();
        }

        public void TriggerHaptic()
        {
            if (!_vibrateOn) return;
            PlatformServiceRegistry.Active.TriggerHaptic(true);
        }

        private bool CanPlayClip(AudioClip clip, float minIntervalSec)
        {
            if (minIntervalSec <= 0f) return true;
            float now = Time.unscaledTime;
            if (_lastPlayTimes.TryGetValue(clip, out float last) && now - last < minIntervalSec)
                return false;
            _lastPlayTimes[clip] = now;
            return true;
        }

        private void PlaySfx(AudioClip clip, float vol, float minIntervalSec = 0f, bool randomizePitch = false)
        {
            if (!_sfxOn || _sfxSource == null || clip == null || !CanPlayClip(clip, minIntervalSec)) return;
            float scale = PerceptualGain(_masterVol) * PerceptualGain(_sfxVol);
            if (scale > 0.001f)
            {
                _sfxSource.pitch = randomizePitch ? UnityEngine.Random.Range(0.96f, 1.04f) : 1f;
                _sfxSource.PlayOneShot(clip, vol * scale);
            }
        }

        private void BuildProceduralClips()
        {
            // Pentatonic frequencies (D major pentatonic: D4, E4, F#4, A4, B4, D5, E5, F#5, A5)
            _clickClip        = CreateToneSweep("Click", 660f, 880f, 0.055f, 0.35f, false);
            _shootClip        = CreateToneSweep("Shoot", 420f, 170f, 0.085f, 0.40f, false);
            _coinClip         = CreateArpeggio("Coin", new[] { 880f, 1174.66f }, 0.075f, 0.45f);
            _jackpotClip      = CreateArpeggio("Jackpot", new[] { 587.33f, 739.99f, 880f, 1174.66f, 1479.98f }, 0.09f, 0.55f);
            _freezeClip       = CreateArpeggio("Freeze", new[] { 1479.98f, 1318.51f, 1174.66f, 1760f }, 0.095f, 0.42f);
            _guardCounterClip = CreateArpeggio("GuardCounter", new[] { 587.33f, 880f, 1174.66f }, 0.11f, 0.58f);
            _thunderClip      = CreateToneSweep("Thunder", 920f, 140f, 0.28f, 0.55f, true);
            _shockwaveClip    = CreateToneSweep("Shockwave", 260f, 68f, 0.34f, 0.62f, true);
            _bossAttackClip   = CreateToneSweep("BossAttack", 190f, 55f, 0.42f, 0.68f, true);
            _exposeBreakClip  = CreateArpeggio("ExposeBreak", new[] { 739.99f, 1174.66f, 1479.98f, 1760f }, 0.055f, 0.62f);
            _fireworkClip     = CreateArpeggio("Fireworks", new[] { 587.33f, 880f, 1174.66f, 1479.98f, 1760f, 1174.66f }, 0.068f, 0.64f);
            _guzhengCoinClip  = CreateArpeggio("GuzhengGold", new[] { 739.99f, 987.77f, 1479.98f }, 0.055f, 0.50f);
            _laserClip        = CreateToneSweep("DragonLaser", 320f, 1240f, 0.48f, 0.68f, true);
            _vortexClip       = CreateToneSweep("VortexPull", 520f, 110f, 0.44f, 0.64f, true);
            _eggCrackClip     = CreateArpeggio("EggCrack", new[] { 739.99f, 987.77f, 1174.66f, 1760f }, 0.06f, 0.60f);
            _bgmClip          = CreatePentatonicAmbientLoop();
        }

        private static AudioClip CreateToneSweep(string name, float startHz, float endHz, float durationSec, float amp, bool addNoise)
        {
            int samples = Mathf.Max(64, Mathf.RoundToInt(SampleRate * durationSec));
            float[] data = new float[samples];
            double phase = 0.0;
            uint rng = 2463534242u;
            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / samples;
                float freq = Mathf.Lerp(startHz, endHz, t);
                phase += 2.0 * Math.PI * freq / SampleRate;
                float env = Mathf.Sin(Mathf.Min(1f, t * 12f) * Mathf.PI * 0.5f) * (1f - t) * (1f - t);
                float sample = (float)Math.Sin(phase) * 0.78f + (float)Math.Sin(phase * 2.0) * 0.22f;
                if (addNoise)
                {
                    rng ^= rng << 13; rng ^= rng >> 17; rng ^= rng << 5;
                    float n = ((rng & 0xFFFF) / 32768f) - 1f;
                    sample = sample * 0.65f + n * 0.35f;
                }
                data[i] = Mathf.Clamp(sample * env * amp, -1f, 1f);
            }
            var clip = AudioClip.Create(name, samples, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip CreateArpeggio(string name, float[] notes, float stepSec, float amp)
        {
            int stepSamples = Mathf.Max(64, Mathf.RoundToInt(SampleRate * stepSec));
            int totalSamples = stepSamples * notes.Length + SampleRate / 5;
            float[] data = new float[totalSamples];
            for (int n = 0; n < notes.Length; n++)
            {
                int start = n * stepSamples;
                int len = Math.Min(totalSamples - start, stepSamples * 3);
                float hz = notes[n];
                for (int i = 0; i < len; i++)
                {
                    float t = (float)i / len;
                    float env = Mathf.Min(1f, t * 20f) * Mathf.Pow(1f - t, 1.8f);
                    float s = Mathf.Sin(2f * Mathf.PI * hz * i / SampleRate) * 0.8f
                            + Mathf.Sin(4f * Mathf.PI * hz * i / SampleRate) * 0.2f;
                    data[start + i] = Mathf.Clamp(data[start + i] + s * env * amp, -1f, 1f);
                }
            }
            var clip = AudioClip.Create(name, totalSamples, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip CreatePentatonicAmbientLoop()
        {
            // Gentle 8-second Daoist guzheng-like sea ambiance loop
            float[] melody = { 293.66f, 369.99f, 440.00f, 587.33f, 493.88f, 440.00f, 369.99f, 329.63f };
            float noteDur = 1.0f;
            int totalSamples = Mathf.RoundToInt(SampleRate * melody.Length * noteDur);
            float[] data = new float[totalSamples];
            for (int n = 0; n < melody.Length; n++)
            {
                int start = Mathf.RoundToInt(n * noteDur * SampleRate);
                int len = Mathf.RoundToInt(1.35f * SampleRate);
                float hz = melody[n];
                for (int i = 0; i < len; i++)
                {
                    int idx = (start + i) % totalSamples;
                    float t = (float)i / len;
                    float env = Mathf.Min(1f, t * 18f) * Mathf.Pow(1f - t, 2.2f);
                    float s = Mathf.Sin(2f * Mathf.PI * hz * i / SampleRate) * 0.72f
                            + Mathf.Sin(4f * Mathf.PI * hz * i / SampleRate) * 0.18f
                            + Mathf.Sin(1f * Mathf.PI * hz * i / SampleRate) * 0.10f;
                    data[idx] = Mathf.Clamp(data[idx] + s * env * 0.28f, -1f, 1f);
                }
            }
            var clip = AudioClip.Create("DaoistSeaLoop", totalSamples, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
