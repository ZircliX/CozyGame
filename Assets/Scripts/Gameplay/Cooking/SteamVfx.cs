using UnityEngine;

namespace CozyGame.Gameplay.Cooking
{
    /// <summary>
    /// Fumée (ParticleSystem) au-dessus d'une machine ou d'une tasse : une machine fume pendant la chauffe et tant que la
    /// boisson attend d'être versée ; une tasse fume dès qu'elle contient une boisson (les toppings seuls ne comptent pas).
    /// La source est cherchée dans les parents ; les bouffées déjà émises finissent leur vie à l'arrêt.
    /// </summary>
    [RequireComponent(typeof(ParticleSystem))]
    public class SteamVfx : MonoBehaviour
    {
        [Tooltip("Vide : la machine parente, s'il y en a une.")]
        [SerializeField] private Machine machine;
        [Tooltip("Vide : la tasse parente, s'il y en a une (utilisée sans machine).")]
        [SerializeField] private Container cup;

        private ParticleSystem particles;

        private void Awake()
        {
            particles = GetComponent<ParticleSystem>();
            if (machine == null)
                machine = GetComponentInParent<Machine>();
            if (machine == null && cup == null)
                cup = GetComponentInParent<Container>();
        }

        private void OnEnable() => Apply(force: true);

        private void Update() => Apply(force: false);

        private bool IsHot =>
            machine != null ? machine.State != Machine.MachineState.Empty
            : cup != null && cup.Ingredients.Count > 0;

        private void Apply(bool force)
        {
            bool hot = IsHot;
            if (hot && (force || !particles.isEmitting))
                particles.Play(true);
            else if (!hot && (force || particles.isEmitting))
                particles.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        }
    }
}
