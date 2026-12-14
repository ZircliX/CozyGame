using Ami.BroAudio;
using CozyGame.Gameplay.Progression;
using UnityEngine;
using UnityEngine.Serialization;

namespace CozyGame.Gameplay.Cooking
{
    [CreateAssetMenu(fileName = "New Machine", menuName = "CozyGame/Machine")]
    public class MachineData : UnlockableData
    {
        [field: SerializeField] public string MachineName { get; private set; }
        [field: SerializeField] public string MachineDescription { get; private set; }

        [field: Tooltip("Temps de chauffe, en secondes.")]
        [field: SerializeField, Min(0f)] public float WorkDuration { get; private set; } = 5f;

        [field: Tooltip("Ingrédient fourni par la machine elle-même (le lait du chauffe-lait) : un clic sur la machine vide lance la chauffe, sans bouteille. Vide = il faut verser une bouteille.")]
        [field: SerializeField] public IngredientData BuiltInIngredient { get; private set; }

        [field: Tooltip("Ce qu'on peut verser dans la machine (ignoré si elle a un ingrédient intégré). Vide = tous les ingrédients (jamais les toppings).")]
        [field: SerializeField, FormerlySerializedAs("<CraftableIngredients>k__BackingField")]
        public IngredientData[] AcceptedIngredients { get; private set; }

        [field: Tooltip("Son joué pendant la chauffe, en 3D sur la machine, coupé quand c'est prêt (boucle de la marmite, du chauffe-lait...).")]
        [field: SerializeField] public SoundID WorkSound { get; private set; }

        public override string DisplayName => NameOrAssetName(MachineName);
    }
}
