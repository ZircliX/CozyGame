using System;
using System.IO;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;

namespace CozyGame.Gameplay.Camera
{
    /// <summary>
    /// Prend une photo du rendu d'une caméra, sans l'UI, et l'enregistre en PNG dans les fichiers du jeu.
    /// </summary>
    /// <remarks>
    /// La caméra est re-rendue dans une RenderTexture dédiée : les Canvas en "Screen Space - Overlay"
    /// n'y sont jamais dessinés, et les calques de <see cref="hiddenLayers"/> (UI par défaut) sont retirés
    /// du culling mask le temps de la capture pour exclure aussi les Canvas World Space / Screen Space - Camera.
    /// Les photos sont enregistrées dans <see cref="PhotosDirectory"/>
    /// (sous Windows : %USERPROFILE%\AppData\LocalLow\&lt;Company&gt;\&lt;Product&gt;\Photos).
    /// </remarks>
    public class PhotoCapture : MonoBehaviour
    {
        private const int UILayer = 5;

        [Tooltip("Caméra photographiée. Si vide, Camera.main est utilisée.")]
        [SerializeField] private UnityEngine.Camera targetCamera;

        [Header("Capture")]
        [Tooltip("Calques masqués pendant la capture (UI, viseur, mains du joueur...).")]
        [SerializeField] private LayerMask hiddenLayers = 1 << UILayer;
        [Tooltip("Multiplie la résolution de l'écran (2 = photo deux fois plus grande que l'écran).")]
        [SerializeField, Range(1, 4)] private int resolutionMultiplier = 1;

        [Header("Save")]
        [SerializeField] private string folderName = "Photos";
        [SerializeField] private string filePrefix = "Photo";

        /// <summary>Appelé sur le thread principal avec le chemin complet de la photo enregistrée.</summary>
        public event Action<string> PhotoSaved;

        public bool IsCapturing { get; private set; }
        public string PhotosDirectory => Path.Combine(Application.persistentDataPath, folderName);

        private void Awake()
        {
            if (targetCamera == null)
                targetCamera = UnityEngine.Camera.main;
        }

        /// <summary>Prend une photo sans attendre le résultat (pratique pour un bouton ou un input).</summary>
        public void TakePhoto() => _ = TakePhotoAsync();

        /// <summary>
        /// Prend une photo et renvoie le chemin du fichier enregistré,
        /// ou null si une capture est déjà en cours ou si elle a échoué.
        /// </summary>
        public async Awaitable<string> TakePhotoAsync()
        {
            if (IsCapturing)
                return null;

            IsCapturing = true;
            try
            {
                // Fin de frame : Cinemachine a placé la caméra, la photo correspond exactement à l'image affichée.
                await Awaitable.EndOfFrameAsync(destroyCancellationToken);

                if (targetCamera == null)
                {
                    Debug.LogError("[PhotoCapture] Aucune caméra à photographier.", this);
                    return null;
                }

                int maxSize = SystemInfo.maxTextureSize;
                int width = Mathf.Min(targetCamera.pixelWidth * resolutionMultiplier, maxSize);
                int height = Mathf.Min(targetCamera.pixelHeight * resolutionMultiplier, maxSize);
                GraphicsFormat format = QualitySettings.activeColorSpace == ColorSpace.Linear
                    ? GraphicsFormat.R8G8B8A8_SRGB
                    : GraphicsFormat.R8G8B8A8_UNorm;

                // Les API Unity (persistentDataPath...) ne sont accessibles que depuis le thread principal.
                string directory = PhotosDirectory;
                string path = Path.Combine(directory, $"{filePrefix}_{DateTime.Now:yyyy-MM-dd_HH-mm-ss-fff}.png");

                byte[] pixels;
                RenderTexture renderTexture = RenderTexture.GetTemporary(new RenderTextureDescriptor(width, height, format, 24));
                try
                {
                    RenderWithoutHiddenLayers(renderTexture);
                    pixels = await ReadPixelsAsync(renderTexture);
                }
                finally
                {
                    RenderTexture.ReleaseTemporary(renderTexture);
                }

                // L'encodage PNG est coûteux : on le fait hors du thread principal pour éviter un freeze.
                await Awaitable.BackgroundThreadAsync();
                try
                {
                    SavePng(pixels, format, width, height, directory, path);
                }
                finally
                {
                    await Awaitable.MainThreadAsync();
                }

                PhotoSaved?.Invoke(path);
                return path;
            }
            catch (OperationCanceledException)
            {
                // Le composant a été détruit pendant la capture.
                return null;
            }
            catch (Exception exception)
            {
                Debug.LogException(exception, this);
                return null;
            }
            finally
            {
                IsCapturing = false;
            }
        }

        private void RenderWithoutHiddenLayers(RenderTexture destination)
        {
            int previousCullingMask = targetCamera.cullingMask;
            targetCamera.cullingMask &= ~hiddenLayers.value;
            try
            {
                var request = new RenderPipeline.StandardRequest { destination = destination };
                if (RenderPipeline.SupportsRenderRequest(targetCamera, request))
                {
                    // URP : rend la caméra (et sa stack éventuelle) avec son post-process dans la texture.
                    RenderPipeline.SubmitRenderRequest(targetCamera, request);
                    return;
                }

                RenderTexture previousTarget = targetCamera.targetTexture;
                targetCamera.targetTexture = destination;
                try
                {
                    targetCamera.Render();
                }
                finally
                {
                    targetCamera.targetTexture = previousTarget;
                }
            }
            finally
            {
                targetCamera.cullingMask = previousCullingMask;
            }
        }

        private static async Awaitable<byte[]> ReadPixelsAsync(RenderTexture source)
        {
            if (SystemInfo.supportsAsyncGPUReadback)
            {
                AsyncGPUReadbackRequest request = await AsyncGPUReadback.RequestAsync(source, 0);
                if (request.hasError)
                    throw new InvalidOperationException("[PhotoCapture] La lecture GPU de la photo a échoué.");

                return request.GetData<byte>().ToArray();
            }

            // Repli synchrone pour les plateformes sans lecture GPU asynchrone (bloque le temps que le GPU termine).
            var texture = new Texture2D(source.width, source.height, source.graphicsFormat, TextureCreationFlags.None);
            RenderTexture previousActive = RenderTexture.active;
            try
            {
                RenderTexture.active = source;
                texture.ReadPixels(new Rect(0, 0, source.width, source.height), 0, 0, false);
                return texture.GetRawTextureData();
            }
            finally
            {
                RenderTexture.active = previousActive;
                Destroy(texture);
            }
        }

        private static void SavePng(byte[] pixels, GraphicsFormat format, int width, int height, string directory, string path)
        {
            // L'alpha sorti du rendu n'est pas fiable (skybox, post-process) : on force une image opaque.
            for (int i = 3; i < pixels.Length; i += 4)
                pixels[i] = byte.MaxValue;

            byte[] png = ImageConversion.EncodeArrayToPNG(pixels, format, (uint)width, (uint)height);
            Directory.CreateDirectory(directory);
            File.WriteAllBytes(path, png);
        }
    }
}
