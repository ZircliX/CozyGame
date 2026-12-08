using UnityEngine;

namespace CozyGame.Gameplay.Cooking
{
    [CreateAssetMenu(fileName = "New Topping", menuName = "CozyGame/Topping")]
    public class ToppingData : IngredientData
    {
        [field: Tooltip("Modèle affiché sur la tasse quand le topping y est déposé (voir ContainerVisual).")]
        [field: SerializeField] public GameObject Visual { get; private set; }
    }
}
