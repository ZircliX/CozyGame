using System.Collections.Generic;
using CozyGame.Gameplay.Character;
using CozyGame.Gameplay.Cooking;
using CozyGame.Gameplay.Progression;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace CozyGame.Gameplay.UI
{
    /// <summary>
    /// Carnet de recettes : ouvert et fermé avec R (action « RecipeBook ») ou la croix ; le joueur est figé
    /// tant qu'il est ouvert. Reconstruit à chaque ouverture depuis le catalogue et la réputation : une section par
    /// machine (« Pot (1/3) »), repliable, avec la fiche de chaque recette débloquée et une fiche « ??? » sinon.
    /// </summary>
    public class RecipeBookView : MonoBehaviour
    {
        [Tooltip("Vide : celui de la scène.")]
        [SerializeField] private ReputationManager reputation;
        [Tooltip("Vide : celui du joueur de la scène.")]
        [SerializeField] private PlayerControlLock controlLock;
        [Tooltip("Sections, fiches et fiches verrouillées.")]
        [SerializeField] private UiCatalog catalog;
        [SerializeField] private GameObject overlay;
        [SerializeField] private Button closeButton;
        [Tooltip("En-tête de section d'exemple (« Pot (1/3) ») : copié pour chaque section.")]
        [SerializeField] private GameObject headerTemplate;
        [Tooltip("Fiches d'exemple de la prefab, retirées au lancement.")]
        [SerializeField] private GameObject[] sampleItems = System.Array.Empty<GameObject>();
        [SerializeField] private Sprite openIcon;
        [SerializeField] private Sprite closedIcon;
        [SerializeField] private Sprite lockedIcon;
        [Tooltip("Action du PlayerInput qui ouvre et ferme le carnet.")]
        [SerializeField] private string toggleActionName = "RecipeBook";

        private readonly List<GameObject> built = new();
        private readonly HashSet<UiCatalog.BookSection> collapsed = new();
        private InputAction toggleAction;

        public bool IsOpen => overlay != null && overlay.activeSelf;

        private void Awake()
        {
            foreach (GameObject sample in sampleItems)
            {
                if (sample != null)
                    Destroy(sample);
            }

            HudLocator.SetVisible(headerTemplate, false);
            HudLocator.SetVisible(overlay, false);
            if (closeButton != null)
                closeButton.onClick.AddListener(Close);
        }

        private void Start()
        {
            reputation = HudLocator.Resolve(reputation);
            controlLock = HudLocator.Resolve(controlLock);

            var playerInput = FindAnyObjectByType<PlayerInput>();
            toggleAction = playerInput != null && playerInput.actions != null ? playerInput.actions.FindAction(toggleActionName) : null;
            if (toggleAction != null)
                toggleAction.performed += OnTogglePerformed;
        }

        private void OnDestroy()
        {
            if (toggleAction != null)
                toggleAction.performed -= OnTogglePerformed;

            if (controlLock != null)
                controlLock.Unlock(this);
        }

        private void OnTogglePerformed(InputAction.CallbackContext context) => Toggle();

        public void Toggle()
        {
            if (IsOpen)
                Close();
            else
                Open();
        }

        public void Open()
        {
            if (overlay == null)
                return;

            Rebuild();
            overlay.SetActive(true);
            if (controlLock != null)
                controlLock.Lock(this);
        }

        public void Close()
        {
            HudLocator.SetVisible(overlay, false);
            if (controlLock != null)
                controlLock.Unlock(this);
        }

        private void Rebuild()
        {
            foreach (GameObject item in built)
            {
                // Cachés tout de suite : Destroy n'agit qu'en fin de frame.
                item.SetActive(false);
                Destroy(item);
            }

            built.Clear();
            if (catalog == null || headerTemplate == null)
                return;

            foreach (UiCatalog.BookSection section in catalog.BookSections)
                BuildSection(section);
        }

        private void BuildSection(UiCatalog.BookSection section)
        {
            bool machineUnlocked = section.Machine == null || IsUnlocked(section.Machine);
            bool expanded = !machineUnlocked || !collapsed.Contains(section);

            int unlockedCount = 0;
            foreach (RecipeData recipe in section.Recipes)
            {
                if (IsUnlocked(recipe))
                    unlockedCount++;
            }

            GameObject header = Instantiate(headerTemplate, overlay.transform);
            header.name = $"Recipe_Book_Accordion_Item ({section.Title})";
            header.SetActive(true);
            built.Add(header);

            var title = header.GetComponentInChildren<TMP_Text>(true);
            if (title != null)
                title.text = $"{section.Title} ({unlockedCount}/{section.Recipes.Length})";

            Image icon = FindIcon(header);
            if (icon != null)
                icon.sprite = !machineUnlocked ? lockedIcon : expanded ? openIcon : closedIcon;

            // Une section verrouillée reste dépliée : ses fiches « ??? » montrent ce qui reste à découvrir.
            if (!header.TryGetComponent(out Button button))
                button = header.AddComponent<Button>();

            button.interactable = machineUnlocked;
            button.onClick.AddListener(() => ToggleSection(section));

            if (!expanded)
                return;

            foreach (RecipeData recipe in section.Recipes)
            {
                GameObject prefab = IsUnlocked(recipe) && catalog.TryGet(recipe, out UiCatalog.RecipeEntry entry) && entry.BookItem != null
                    ? entry.BookItem
                    : section.LockedItem;
                if (prefab == null)
                    continue;

                GameObject item = Instantiate(prefab, overlay.transform);
                item.name = prefab.name;
                item.SetActive(true);
                built.Add(item);
            }
        }

        private void ToggleSection(UiCatalog.BookSection section)
        {
            if (!collapsed.Remove(section))
                collapsed.Add(section);

            Rebuild();
        }

        private bool IsUnlocked(UnlockableData item) => reputation != null && reputation.IsUnlocked(item);

        /// <summary>L'icône de l'en-tête : la première image enfant (l'en-tête lui-même peut avoir un fond).</summary>
        private static Image FindIcon(GameObject header)
        {
            foreach (Image image in header.GetComponentsInChildren<Image>(true))
            {
                if (image.gameObject != header)
                    return image;
            }

            return null;
        }
    }
}
