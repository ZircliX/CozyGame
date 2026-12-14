using CozyGame.Gameplay.Interaction;
using UnityEngine;

namespace CozyGame.Gameplay.Cooking
{
    /// <summary>
    /// Ingrédient qu'on tient en main : une bouteille (versée dans une <see cref="Machine"/>)
    /// ou un topping (déposé dans un <see cref="Container"/>).
    /// Une fois utilisé ou lâché, il retourne à sa place (bouteille posée dans la scène)
    /// ou disparaît (topping créé par une <see cref="ItemSource"/>).
    /// </summary>
    [RequireComponent(typeof(Carryable))]
    public class Ingredient : MonoBehaviour, ICarryName
    {
        [SerializeField] private IngredientData data;

        public IngredientData Data => data;

        // Nom de l'asset : en anglais, comme l'UI (le nom des données est en français).
        public string CarryName => data != null ? data.name : null;
        public Carryable Carryable { get; private set; }

        private void Awake()
        {
            Carryable = GetComponent<Carryable>();
        }
    }
}
