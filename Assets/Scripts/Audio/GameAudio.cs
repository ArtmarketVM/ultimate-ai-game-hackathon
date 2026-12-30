using RocketRescue.World;
using UnityEngine;

namespace RocketRescue.Audio
{
    public sealed class GameAudio : MonoBehaviour
    {
        static GameAudio instance;
        AudioSource effects;
        AudioSource music;
        AudioSource fireLoop;
        AudioClip clunk;
        AudioClip honk;
        AudioClip step;
        AudioClip meteorWarning;
        AudioClip meteorImpact;
        AudioClip spray;
        AudioClip engine;
        AudioClip fire;
        bool previousFlight;
        bool previousLaunched;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Create()
        {
            if (instance != null) return;
            GameObject root = new("Game Audio");
            DontDestroyOnLoad(root);
            instance = root.AddComponent<GameAudio>();
        }

        void Awake()
        {
            instance = this;
            effects = gameObject.AddComponent<AudioSource>();
            effects.playOnAwake = false;
            effects.spatialBlend = 0f;
            music = gameObject.AddComponent<AudioSource>();
            music.clip = Resources.Load<AudioClip>("Audio/music");
            music.loop = true;
            music.volume = 0.14f;
            if (music.clip != null) music.Play();
            fireLoop = gameObject.AddComponent<AudioSource>();
            fireLoop.loop = true;
            fireLoop.volume = 0.16f;
            fireLoop.spatialBlend = 0f;

            clunk = Resources.Load<AudioClip>("Audio/clunk");
            honk = Resources.Load<AudioClip>("Audio/honk");
            step = CreateNoise("Footstep", 0.095f, 0.42f, 65f);
            meteorWarning = CreateSweep("Meteor Warning", 0.72f, 820f, 190f, 0.22f);
            meteorImpact = CreateNoise("Meteor Impact", 0.48f, 0.95f, 34f);
            spray = CreateNoise("Extinguisher", 0.38f, 0.38f, 2100f);
            engine = CreateTone("Rocket Engine", 1.25f, 58f, 0.35f, true);
            fire = CreateNoise("Fire Loop", 1.4f, 0.20f, 620f);
            fireLoop.clip = fire;
        }

        void Update()
        {
            if (!PrototypeState.HasLaunched) previousLaunched = false;
            if (PrototypeState.FlightActive != previousFlight)
            {
                previousFlight = PrototypeState.FlightActive;
                if (previousFlight)
                {
                    Play(engine, 0.75f, 0.92f);
                    fireLoop.Play();
                }
                else fireLoop.Stop();
            }
            if (PrototypeState.HasLaunched && !previousLaunched)
            {
                previousLaunched = true;
                Play(engine, 1f, 0.72f);
            }
        }

        public static void PlayStep(float speed)
        {
            if (instance == null) return;
            instance.effects.pitch = Random.Range(0.88f, 1.08f) + Mathf.Clamp01(speed / 10f) * 0.08f;
            instance.effects.PlayOneShot(instance.step, 0.24f);
            instance.effects.pitch = 1f;
        }

        public static void PlayClunk(float volume = 0.65f) => instance?.Play(instance.clunk, volume, Random.Range(0.92f, 1.07f));
        public static void PlayMonster() => instance?.Play(instance.honk, 0.55f, Random.Range(0.82f, 1.05f));
        public static void PlayMeteorWarning() => instance?.Play(instance.meteorWarning, 0.42f, 1f);
        public static void PlayMeteorImpact() => instance?.Play(instance.meteorImpact, 0.85f, Random.Range(0.9f, 1.04f));
        public static void PlaySpray() => instance?.Play(instance.spray, 0.48f, Random.Range(0.94f, 1.06f));

        public static void MeteorAt(Vector3 position, bool warning)
        {
            if (instance == null) return;
            instance.PlayAt(warning ? instance.meteorWarning : instance.meteorImpact, position, warning ? 0.65f : 0.9f);
        }

        public static void ClunkAt(Vector3 position, float volume = 0.65f)
        {
            if (instance != null) instance.PlayAt(instance.clunk, position, volume);
        }

        void PlayAt(AudioClip clip, Vector3 position, float volume)
        {
            if (clip == null) return;
            GameObject voice = new("Spatial Sound");
            voice.transform.position = position;
            AudioSource source = voice.AddComponent<AudioSource>();
            source.clip = clip;
            source.spatialBlend = 1f;
            source.minDistance = 3f;
            source.maxDistance = 45f;
            source.rolloffMode = AudioRolloffMode.Linear;
            source.volume = volume;
            source.pitch = Random.Range(0.94f, 1.06f);
            source.Play();
            Destroy(voice, clip.length / source.pitch + 0.1f);
        }

        void Play(AudioClip clip, float volume, float pitch)
        {
            if (clip == null) return;
            effects.pitch = pitch;
            effects.PlayOneShot(clip, volume);
            effects.pitch = 1f;
        }

        static AudioClip CreateTone(string name, float duration, float frequency, float volume, bool harmonic)
        {
            const int rate = 22050;
            int count = Mathf.CeilToInt(duration * rate);
            float[] data = new float[count];
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)rate;
                float envelope = Mathf.Min(1f, t * 12f) * Mathf.Min(1f, (duration - t) * 5f);
                float value = Mathf.Sin(t * frequency * Mathf.PI * 2f);
                if (harmonic) value += Mathf.Sin(t * frequency * 2f * Mathf.PI * 2f) * 0.35f;
                data[i] = value * volume * envelope;
            }
            AudioClip clip = AudioClip.Create(name, count, 1, rate, false); clip.SetData(data, 0); return clip;
        }

        static AudioClip CreateSweep(string name, float duration, float from, float to, float volume)
        {
            const int rate = 22050;
            int count = Mathf.CeilToInt(duration * rate); float[] data = new float[count]; float phase = 0f;
            for (int i = 0; i < count; i++)
            {
                float progress = i / (float)count;
                phase += Mathf.Lerp(from, to, progress) / rate;
                data[i] = Mathf.Sin(phase * Mathf.PI * 2f) * volume * Mathf.Sin(progress * Mathf.PI);
            }
            AudioClip clip = AudioClip.Create(name, count, 1, rate, false); clip.SetData(data, 0); return clip;
        }

        static AudioClip CreateNoise(string name, float duration, float volume, float smoothing)
        {
            const int rate = 22050;
            int count = Mathf.CeilToInt(duration * rate); float[] data = new float[count]; float filtered = 0f;
            float blend = Mathf.Clamp01(smoothing / rate);
            for (int i = 0; i < count; i++)
            {
                float progress = i / (float)count;
                filtered = Mathf.Lerp(filtered, Random.Range(-1f, 1f), blend);
                data[i] = filtered * volume * Mathf.Sin(progress * Mathf.PI);
            }
            AudioClip clip = AudioClip.Create(name, count, 1, rate, false); clip.SetData(data, 0); return clip;
        }
    }
}
