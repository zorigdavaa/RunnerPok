using UnityEngine;
using System.Collections;
using System.Collections.Generic;

namespace ZPackage
{
    [RequireComponent(typeof(AudioSource))]
    public class SoundManager : MonoBehaviour
    {
        public static SoundManager Instance { get; private set; }

        [System.Serializable]
        public class Sound
        {
            public AudioClip clip;
            [HideInInspector]
            public int simultaneousPlayCount = 0;
        }

        [Header("Max number allowed of same sounds playing together")]
        public int maxSimultaneousSounds = 7;

        public Sound background;
        public Sound button;
        public Sound score;
        public Sound collision;
        public Sound Swing;
        public Sound charge;
        public Sound coin;
        public Sound unlock;
        public Sound gameOver;
        public Sound tick;
        public Sound rewarded;

        [Header("Music, next to 'background', which plays during a run")]
        public Sound menuMusic;
        public Sound fightMusic;
        [Range(0, 1)] public float musicVolume = 0.5f;

        [Header("Run and fight")]
        public Sound go;
        public Sound jump, slide, land, launch, hurt, splash;
        public Sound hit, crit, enemyDown, bossDown;
        public Sound win;

        public delegate void OnMuteStatusChanged(bool isMuted);

        public static event OnMuteStatusChanged MuteStatusChanged;

        public delegate void OnMusicStatusChanged(bool isOn);

        public static event OnMusicStatusChanged MusicStatusChanged;

        enum PlayingState
        {
            Playing,
            Paused,
            Stopped
        }

        private AudioSource audioSource;
        // Two decks, so one track can fade out while the next fades in.
        private readonly AudioSource[] decks = new AudioSource[2];
        private int deck;
        private float ducked = 1f, duckUntil;
        private const float FadeSeconds = 0.6f;
        // Every voice has its own pitch, which PlayOneShot on one source cannot do.
        private readonly AudioSource[] voices = new AudioSource[10];
        private int nextVoice;
        private readonly Dictionary<Sound, float> lastPlayed = new Dictionary<Sound, float>();
        private PlayingState musicState = PlayingState.Stopped;
        private const string MUTE_PREF_KEY = "MutePreference";
        private const int MUTED = 1;
        private const int UN_MUTED = 0;
        private const string MUSIC_PREF_KEY = "MusicPreference";
        private const int MUSIC_OFF = 0;
        private const int MUSIC_ON = 1;


        void Awake()
        {
            if (Instance)
            {
                Destroy(gameObject);
            }
            else
            {
                Instance = this;
                DontDestroyOnLoad(gameObject);

                // Get audio source component
                audioSource = GetComponent<AudioSource>();
                for (int i = 0; i < decks.Length; i++)
                {
                    decks[i] = AddSource();
                    decks[i].loop = true;
                    decks[i].volume = 0;
                    decks[i].ignoreListenerVolume = true; // sound off leaves the music on
                    decks[i].priority = 0;
                }
                for (int i = 0; i < voices.Length; i++) voices[i] = AddSource();
            }

            AudioSource AddSource()
            {
                AudioSource source = gameObject.AddComponent<AudioSource>();
                source.playOnAwake = false;
                return source;
            }
        }

        void Start()
        {
            if (Instance != this) return;
            // Set mute based on the valued stored in PlayerPrefs
            SetMute(IsMuted());
        }

        void Update()
        {
            ducked = Mathf.MoveTowards(ducked, Time.unscaledTime < duckUntil ? 0.25f : 1f, Time.unscaledDeltaTime * 3f);
            float loud = musicState == PlayingState.Playing ? musicVolume * ducked : 0f;
            for (int i = 0; i < decks.Length; i++)
            {
                float target = i == deck ? loud : 0f;
                decks[i].volume = Mathf.MoveTowards(decks[i].volume, target, musicVolume / FadeSeconds * Time.unscaledDeltaTime);
                if (i != deck && decks[i].isPlaying && decks[i].volume <= 0f) decks[i].Stop();
            }
        }

        /// <summary>Plays one effect. The same effect is not started twice within a few hundredths of a second.</summary>
        public void Play(Sound sound, float volume = 1f, float pitch = 1f, float gap = 0.04f)
        {
            if (sound == null || !sound.clip || IsMuted()) return;
            if (lastPlayed.TryGetValue(sound, out float last) && Time.unscaledTime - last < gap) return;
            lastPlayed[sound] = Time.unscaledTime;
            AudioSource voice = voices[nextVoice];
            nextVoice = (nextVoice + 1) % voices.Length;
            voice.clip = sound.clip;
            voice.volume = volume;
            voice.pitch = pitch;
            voice.Play();
        }

        /// <summary>Lowers the music for a moment, so a big sound stands out.</summary>
        public void Duck(float seconds) => duckUntil = Time.unscaledTime + seconds;

        /// <summary>
        /// Plays the given sound with option to progressively scale down volume of multiple copies of same sound playing at
        /// the same time to eliminate the issue that sound amplitude adds up and becomes too loud.
        /// </summary>
        /// <param name="sound">Sound.</param>
        /// <param name="autoScaleVolume">If set to <c>true</c> auto scale down volume of same sounds played together.</param>
        /// <param name="maxVolumeScale">Max volume scale before scaling down.</param>
        public void PlaySound(Sound sound, bool autoScaleVolume = true, float maxVolumeScale = 1f)
        {
            StartCoroutine(CRPlaySound(sound, autoScaleVolume, maxVolumeScale));

            IEnumerator CRPlaySound(Sound sound, bool autoScaleVolume = true, float maxVolumeScale = 1f)
            {
                if (sound.simultaneousPlayCount >= maxSimultaneousSounds)
                {
                    yield break;
                }

                sound.simultaneousPlayCount++;

                float vol = maxVolumeScale;

                // Scale down volume of same sound played subsequently
                if (autoScaleVolume && sound.simultaneousPlayCount > 0)
                {
                    vol = vol / (float)(sound.simultaneousPlayCount);
                }

                audioSource.PlayOneShot(sound.clip, vol);

                // Wait til the sound almost finishes playing then reduce play count
                float delay = sound.clip.length * 0.7f;

                yield return new WaitForSeconds(delay);

                sound.simultaneousPlayCount--;
            }
        }
        public void PlaySound(Sound sound)
        {
            audioSource.PlayOneShot(sound.clip);
        }

        /// <summary>
        /// Plays the given music.
        /// </summary>
        /// <param name="music">Music.</param>
        /// <param name="loop">If set to <c>true</c> loop.</param>
        public void PlayMusic(Sound music, bool loop = true)
        {
            if (music == null || !music.clip) return;
            // Also remembered while music is off, so turning it on starts the right track.
            if (decks[deck].clip != music.clip || !decks[deck].isPlaying && musicState != PlayingState.Paused)
            {
                deck = 1 - deck;
                decks[deck].clip = music.clip;
                decks[deck].volume = 0;
                decks[deck].Play();
            }
            decks[deck].loop = loop;
            musicState = PlayingState.Playing;
            if (IsMusicOff()) PauseMusic();
        }

        /// <summary>
        /// Pauses the music.
        /// </summary>
        public void PauseMusic()
        {
            if (musicState == PlayingState.Playing)
            {
                decks[deck].Pause();
                musicState = PlayingState.Paused;
            }
        }

        /// <summary>
        /// Resumes the music.
        /// </summary>
        public void ResumeMusic()
        {
            if (musicState == PlayingState.Paused)
            {
                decks[deck].UnPause();
                musicState = PlayingState.Playing;
            }
        }

        /// <summary>
        /// Stop music.
        /// </summary>
        public void StopMusic()
        {
            foreach (AudioSource source in decks) source.Stop();
            musicState = PlayingState.Stopped;
        }

        /// <summary>
        /// Determines whether sound is muted.
        /// </summary>
        /// <returns><c>true</c> if sound is muted; otherwise, <c>false</c>.</returns>
        public bool IsMuted()
        {
            return (PlayerPrefs.GetInt(MUTE_PREF_KEY, UN_MUTED) == MUTED);
        }

        public bool IsMusicOff()
        {
            return (PlayerPrefs.GetInt(MUSIC_PREF_KEY, MUSIC_ON) == MUSIC_OFF);
        }

        /// <summary>
        /// Toggles the mute status.
        /// </summary>
        public void ToggleMute()
        {
            // Toggle current mute status
            bool mute = !IsMuted();

            if (mute)
            {
                // Muted
                PlayerPrefs.SetInt(MUTE_PREF_KEY, MUTED);
                MuteStatusChanged?.Invoke(true);
            }
            else
            {
                // Un-muted
                PlayerPrefs.SetInt(MUTE_PREF_KEY, UN_MUTED);
                MuteStatusChanged?.Invoke(false);
            }

            SetMute(mute);
        }

        /// <summary>
        /// Toggles the mute status.
        /// </summary>
        public void ToggleMusic()
        {
            if (IsMusicOff())
            {
                // Turn music ON
                PlayerPrefs.SetInt(MUSIC_PREF_KEY, MUSIC_ON);
                if (musicState == PlayingState.Paused)
                {
                    ResumeMusic();
                }
                MusicStatusChanged?.Invoke(true);
            }
            else
            {
                // Turn music OFF
                PlayerPrefs.SetInt(MUSIC_PREF_KEY, MUSIC_OFF);
                if (musicState == PlayingState.Playing)
                {
                    PauseMusic();
                }
                MusicStatusChanged?.Invoke(false);
            }
        }

        void SetMute(bool isMuted)
        {
            audioSource.mute = isMuted;
            AudioListener.volume = isMuted ? 0 : 1; // also reaches the sounds built into the effect prefabs
        }
    }
}
