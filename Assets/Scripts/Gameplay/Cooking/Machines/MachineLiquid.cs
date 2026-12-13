using UnityEngine;

namespace CozyGame.Gameplay.Cooking
{
    /// <summary>
    /// Surface du liquide dans une machine (la marmite) : visible quand la chauffe est finie et que le couvercle s'ouvre,
    /// de la couleur de ce qui a chauffé ; cachée pendant la chauffe et dès qu'une tasse est remplie.
    /// </summary>
    public class MachineLiquid : MonoBehaviour
    {
        [Tooltip("Vide : la Machine de ce GameObject ou d'un parent.")]
        [SerializeField] private Machine machine;

        [Tooltip("Le disque de liquide, à la hauteur du contenu. Son matériau est remplacé par celui de l'ingrédient chauffé s'il en a un.")]
        [SerializeField] private Renderer liquid;

        private Material defaultMaterial;

        private void Awake()
        {
            if (machine == null)
                machine = GetComponentInParent<Machine>();

            if (liquid != null)
                defaultMaterial = liquid.sharedMaterial;

            if (machine != null)
                machine.StateChanged += Refresh;

            Refresh(machine);
        }

        private void OnDestroy()
        {
            if (machine != null)
                machine.StateChanged -= Refresh;
        }

        private void Refresh(Machine _)
        {
            if (liquid == null)
                return;

            bool ready = machine != null && machine.State == Machine.MachineState.Ready;
            liquid.gameObject.SetActive(ready);
            if (!ready)
                return;

            Material material = machine.Content != null ? machine.Content.LiquidMaterial : null;
            liquid.sharedMaterial = material != null ? material : defaultMaterial;
        }
    }
}
