using CozyGame.Gameplay.Recipes;
using UnityEngine;

namespace CozyGame.Gameplay.Machines
{
    [CreateAssetMenu(fileName = "New Machine", menuName = "CozyGame/Machine")]
    public class MachineData : ScriptableObject
    {
        [field: SerializeField] public string MachineName { get; private set; }
        [field: SerializeField] public string MachineDescription { get; private set; }
        [field: SerializeField] public string WorkDuration { get; private set; }
        [field: SerializeField] public IngredientData[] CraftableIngredients { get; private set; }
    }
}