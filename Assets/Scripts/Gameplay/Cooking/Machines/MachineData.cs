using UnityEngine;
using UnityEngine.Serialization;

namespace CozyGame.Gameplay.Cooking
{
    [CreateAssetMenu(fileName = "New Machine", menuName = "CozyGame/Machine")]
    public class MachineData : ScriptableObject
    {
        [field: SerializeField] public string MachineName { get; private set; }
        [field: SerializeField] public string MachineDescription { get; private set; }

        [field: Tooltip("Temps de chauffe, en secondes.")]
        [field: SerializeField, Min(0f)] public float WorkDuration { get; private set; } = 5f;

        [field: Tooltip("Ce qu'on peut verser dans la machine. Vide = tous les ingrédients (jamais les toppings).")]
        [field: SerializeField, FormerlySerializedAs("<CraftableIngredients>k__BackingField")]
        public IngredientData[] AcceptedIngredients { get; private set; }
    }
}
