using System;
using Ami.BroAudio;
using CozyGame.Core;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CozyGame.Gameplay.Audio
{
    /// <summary>
    /// Point d'entrée des sons du jeu : une ligne là où l'événement a lieu (<c>GameAudio.Play(GameAudio.Sounds.CupPickup)</c>).
    /// Passe par BroAudio ; un son non assigné ne joue rien. Lance aussi la musique de chaque scène (menu ou partie).
    /// </summary>
    public static class GameAudio
    {
        private static GameSounds sounds;
        private static SoundID currentMusic;
        private static Scene musicScene;
        private static int duckCount;

        /// <summary>Les références des sons (Resources/GameSounds.asset).</summary>
        public static GameSounds Sounds
        {
            get
            {
                // Sans l'asset, des références vides : aucun son, mais pas d'erreur.
                if (sounds == null)
                    sounds = Resources.Load<GameSounds>("GameSounds");
                if (sounds == null)
                    sounds = ScriptableObject.CreateInstance<GameSounds>();
                return sounds;
            }
        }

        /// <summary>Chaque son demandé (et assigné), avant qu'il ne joue : pour les tests et le debug.</summary>
        public static event Action<SoundID> Played;

        /// <summary>Joue un son en 2D (UI, objet en main), après <paramref name="delay"/> secondes.</summary>
        public static IAudioPlayer Play(SoundID id, float delay = 0f) => Play(id, null, delay);

        /// <summary>Joue un son en 3D qui suit <paramref name="source"/> (client, machine), ou en 2D si null.</summary>
        public static IAudioPlayer Play(SoundID id, Transform source, float delay = 0f)
        {
            if (!id.IsValid())
                return null;

            Played?.Invoke(id);
            if (!Application.isPlaying)
                return null;

            IAudioPlayer player = source != null ? BroAudio.Play(id, source) : BroAudio.Play(id);
            return delay > 0f ? player?.SetDelay(delay) : player;
        }

        /// <summary>Joue un jingle : la musique baisse le temps qu'il joue.</summary>
        public static IAudioPlayer PlayJingle(SoundID id, float delay = 0f)
        {
            IAudioPlayer player = Play(id, delay);
            if (player == null)
                return null;

            if (duckCount++ == 0)
                BroAudio.SetVolume(BroAudioType.Music, Sounds.DuckedMusicVolume, 0.2f);
            player.OnEnd(_ => Unduck());
            return player;
        }

        /// <summary>Arrête un son en cours (boucle d'une machine) avec un court fondu. Sans effet si déjà fini.</summary>
        public static void Stop(IAudioPlayer player, SoundID id, float fadeOut = 0.3f)
        {
            // Un player fini est recyclé : on ne coupe que s'il joue encore notre son.
            if (player != null && player.IsActive && player.ID.Equals(id))
                player.Stop(fadeOut);
        }

        private static void Unduck()
        {
            duckCount = Mathf.Max(0, duckCount - 1);
            if (duckCount == 0)
                BroAudio.SetVolume(BroAudioType.Music, 1f, 0.5f);
        }

        /// <summary>Musique du menu dans la scène du menu, musique de partie partout ailleurs. Rien ne change si elle joue déjà.</summary>
        public static void PlayMusicFor(Scene scene)
        {
            // Une fois par scène chargée : la scène de départ passe par les deux chemins de Initialize.
            if (scene == musicScene)
                return;

            musicScene = scene;
            GameMetrics metrics = GameMetrics.Global;
            SoundID music = metrics != null && scene.name == metrics.MenuScene ? Sounds.MenuMusic : Sounds.GameplayMusic;
            if (!music.IsValid() || (music.Equals(currentMusic) && Application.isPlaying && music.HasAnyPlayingInstances()))
                return;

            currentMusic = music;
            Play(music)?.AsBGM().SetTransition(Transition.CrossFade, Sounds.MusicCrossfade);
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (mode == LoadSceneMode.Single)
                PlayMusicFor(scene);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Initialize()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        // Au lancement (Play dans l'éditeur), sceneLoaded de la première scène part avant l'abonnement :
        // sans ceci, la musique ne commencerait qu'au premier changement de scène.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void PlayStartSceneMusic() => PlayMusicFor(SceneManager.GetActiveScene());

        // Sans rechargement de domaine en entrant en Play, l'état d'une partie précédente resterait.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Played = null;
            currentMusic = SoundID.Invalid;
            musicScene = default;
            duckCount = 0;
        }
    }
}
