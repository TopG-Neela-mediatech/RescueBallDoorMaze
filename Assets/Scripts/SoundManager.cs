using System.Collections.Generic;
using UnityEngine;

namespace tmkoc.balldoormaze
{
    /// <summary>
    /// Every voice key below is a "voiceover_title" row in AudioXL/Rescue Ball - Audio Script.xlsx;
    /// RuntimeAudioLoader looks clips up by that exact string. Play* methods return the clip length
    /// (or -1 when missing) so callers can pace the game. All calls are safe without RuntimeAudioLoader
    /// (e.g. when the gameplay scene is opened directly in the editor) and without any SFX / music assigned.
    /// The SFX (sfxData) and the music (BGMSource) are clips reused from the earlier Playschool games (mostly Melt The Ice / Bounce To The Rescue),
    /// copied to Assets/ImportedAssets/00Sounds and assigned by the scene builder; see the Audio Script .md section 5.
    /// </summary>
    public class SoundManager : MonoBehaviour
    {
        [SerializeField] private AudioMapper audioMapper = new AudioMapper();
        [SerializeField] private AudioSource bgmSource;
        [SerializeField] private AudioSource sfxSource;
        [Tooltip("Soft rolling loop; its volume and pitch follow the ball's speed.")]
        [SerializeField] private AudioSource rollSource;
        [SerializeField, Range(0f, 1f)] private float rollVolume = 0.35f;
        [SerializeField] private SFXData[] sfxData;

        public enum SfxType
        {
            None, Click, WallTap, Switch, Gate, Shutter, Pocket, Fall, Reload, Mechanism, Latch, Cheer, Confetti, BarrierHit
        }

        [System.Serializable]
        public class SFXData
        {
            public SfxType type;
            public AudioClip clip;
            [Range(0f, 1f)] public float volume = 1f;
        }

        // A line that plays on the first event, then only every Nth event and never inside the cooldown.
        private class VoiceThrottle
        {
            private readonly int every;
            private readonly float cooldown;
            private int count;
            private float last = -100f;
            public VoiceThrottle(int every, float cooldown) { this.every = every; this.cooldown = cooldown; }
            public bool Due()
            {
                bool due = count++ % every == 0 && Time.time - last >= cooldown;
                if (due) last = Time.time;
                return due;
            }
            public void Reset() { count = 0; last = -100f; }
        }

        private readonly VoiceThrottle fallThrottle = new VoiceThrottle(1, 8f);
        private readonly VoiceThrottle idleThrottle = new VoiceThrottle(1, 15f);
        private readonly VoiceThrottle gateThrottle = new VoiceThrottle(1, 15f);
        private readonly VoiceThrottle shutterThrottle = new VoiceThrottle(1, 15f);
        private readonly List<int> sfxMatches = new List<int>();
        private readonly Dictionary<SfxType, int> lastSfx = new Dictionary<SfxType, int>();
        private readonly Dictionary<SfxType, float> lastSfxTime = new Dictionary<SfxType, float>();
        private readonly Dictionary<string[], int> lastPick = new Dictionary<string[], int>();

        public void ResetThrottles()
        {
            fallThrottle.Reset(); idleThrottle.Reset(); gateThrottle.Reset(); shutterThrottle.Reset();
        }

        #region Music + SFX
        public void PlayBGM()
        {
            if (bgmSource == null || bgmSource.clip == null || bgmSource.isPlaying) return;
            bgmSource.Play();
        }
        public void StopBGM() { if (bgmSource != null) bgmSource.Stop(); }

        // A type may have several entries; one is picked at random, never the same twice in a row.
        // The same SFX never stacks inside 100 ms (a ball touching two walls in a corner).
        public void PlaySFX(SfxType type, float volume = 1f)
        {
            if (sfxSource == null || sfxData == null || type == SfxType.None) return;
            if (lastSfxTime.TryGetValue(type, out float t) && Time.unscaledTime - t < 0.1f) return;
            lastSfxTime[type] = Time.unscaledTime;
            sfxMatches.Clear();
            for (int i = 0; i < sfxData.Length; i++)
                if (sfxData[i] != null && sfxData[i].type == type && sfxData[i].clip != null) sfxMatches.Add(i);
            if (sfxMatches.Count == 0) return;
            lastSfx.TryGetValue(type, out int last);
            int pick = sfxMatches[Random.Range(0, sfxMatches.Count)];
            if (sfxMatches.Count > 1 && pick == last)
                pick = sfxMatches[(sfxMatches.IndexOf(pick) + 1) % sfxMatches.Count];
            lastSfx[type] = pick;
            sfxSource.PlayOneShot(sfxData[pick].clip, sfxData[pick].volume * volume);
        }

        /// <summary>Rolling sound: 0 = still, 1 = full speed. Called every frame while the ball can roll.</summary>
        public void SetRoll(float speed01)
        {
            if (rollSource == null || rollSource.clip == null) return;
            float target = Mathf.Clamp01(speed01) * rollVolume;
            rollSource.volume = Mathf.MoveTowards(rollSource.volume, target, Time.unscaledDeltaTime * 2.5f);
            rollSource.pitch = 0.85f + 0.35f * Mathf.Clamp01(speed01);
            if (rollSource.volume > 0.005f && !rollSource.isPlaying) rollSource.Play();
            else if (rollSource.volume <= 0.005f && rollSource.isPlaying) rollSource.Stop();
        }
        #endregion

        #region Voice
        private static RuntimeAudioLoader Loader => RuntimeAudioLoader.Instance;

        public bool IsVoicePlaying => Loader != null && Loader._commonAudioSource != null && Loader._commonAudioSource.isPlaying;

        public void StopVoice()
        {
            if (Loader != null) Loader.StopCommonAudioSource();
        }

        private float Play(string key)
        {
            if (Loader == null || string.IsNullOrEmpty(key)) return -1f;
            return Loader.PlayRuntimeAudio(key);
        }

        private float PlayRandom(string[] keys)
        {
            if (keys == null || keys.Length == 0) return -1f;
            lastPick.TryGetValue(keys, out int last);
            int pick = Random.Range(0, keys.Length);
            if (keys.Length > 1 && pick == last) pick = (pick + 1) % keys.Length;
            lastPick[keys] = pick;
            return Play(keys[pick]);
        }

        private static string At(string[] keys, int i) => keys != null && i >= 0 && i < keys.Length ? keys[i] : null;

        // Low-priority lines never cut a line that is already playing.
        private float PlayIfQuiet(string[] keys) => IsVoicePlaying ? -1f : PlayRandom(keys);

        public float PlayIntroSlide(int slideIndex) => Play(At(audioMapper.introSlides, slideIndex));

        // Ending story, after the last rescue.
        public float PlayOutroSlide(int slideIndex) => Play(At(audioMapper.outroSlides, slideIndex));

        // One merged line per level: the story beat + the objective. Never says a level number.
        public float PlayLevelIntro(int levelIndex) => Play(At(audioMapper.levelIntros, levelIndex));

        // Wall taps, keys and opening gates have no voice: only SFX.
        // The ball dropped into a hole (it comes back at the start).
        public float PlayFall() => fallThrottle.Due() ? PlayIfQuiet(audioMapper.fall) : -1f;
        // The ball leans on a locked gate whose key has not been picked up yet.
        public float PlayGateClosed() => IsVoicePlaying ? -1f : gateThrottle.Due() ? PlayRandom(audioMapper.gateClosed) : -1f;
        // The ball waits at a shut shutter.
        public float PlayShutterWait() => IsVoicePlaying ? -1f : shutterThrottle.Due() ? PlayRandom(audioMapper.shutterWait) : -1f;
        // The time ran out (the retry pop-up follows).
        public float PlayTimeUp() { StopVoice(); return PlayRandom(audioMapper.timeUp); }
        // The ball is in the pocket and the rescue starts.
        public float PlayLevelWin() { StopVoice(); return PlayRandom(audioMapper.levelWin); }
        // The animal is free: one line per level that names it. Follows the short cheer.
        public float PlayLevelOutro(int levelIndex) => Play(At(audioMapper.levelOutros, levelIndex));
        // Must-do steps of level 1: 0 = right button, 1 = left button, 2 = done, free play.
        public float PlayTutorial(int step) => Play(At(audioMapper.tutorial, step));
        // No touch for ~10 s (shown with the hand hint).
        public float PlayIdle() => idleThrottle.Due() ? PlayIfQuiet(audioMapper.idle) : -1f;
        #endregion
    }

    [System.Serializable]
    public class AudioMapper
    {
        public string[] introSlides = { "slide1", "slide2" };
        public string[] outroSlides = { "outro1" };
        public string[] levelIntros = { "levelintro1", "levelintro2", "levelintro3", "levelintro4", "levelintro5",
                                        "levelintro6", "levelintro7", "levelintro8", "levelintro9", "levelintro10" };
        public string[] levelOutros = { "leveloutro1", "leveloutro2", "leveloutro3", "leveloutro4", "leveloutro5",
                                        "leveloutro6", "leveloutro7", "leveloutro8", "leveloutro9", "leveloutro10" };
        public string[] tutorial = { "tutorial1", "tutorial2", "tutorial3" };
        public string[] fall = { "fall1", "fall2", "fall3", "fall4" };
        public string[] gateClosed = { "gateclosed1", "gateclosed2" };
        public string[] shutterWait = { "shutterwait1", "shutterwait2" };
        public string[] levelWin = { "levelwin1", "levelwin2", "levelwin3", "levelwin4" };
        public string[] timeUp = { "timeup1", "timeup2", "timeup3" };
        public string[] idle = { "idle1", "idle2", "idle3", "idle4" };
    }
}
