using DG.Tweening;
using UnityEngine;

namespace CozyGame.Gameplay.UI
{
    /// <summary>
    /// Petites animations d'UI partagées (DOTween). Chaque tween est lié à son objet : il s'arrête si l'objet est détruit,
    /// et une nouvelle animation remplace celle en cours sur le même objet.
    /// </summary>
    public static class UiAnimations
    {
        /// <summary>Apparition : l'objet grandit de 85 % à 100 % avec un léger rebond.</summary>
        public static void PopIn(Transform target, float duration = 0.2f)
        {
            if (target == null)
                return;

            target.DOKill(complete: true);
            if (duration <= 0f)
                return;

            Vector3 scale = target.localScale;
            target.localScale = scale * 0.85f;
            target.DOScale(scale, duration).SetEase(Ease.OutBack).SetLink(target.gameObject);
        }

        /// <summary>Petit coup de « pouce » (mission validée, icône qui arrive sur le carnet...).</summary>
        public static void Punch(Transform target, float strength = 0.15f, float duration = 0.35f)
        {
            if (target == null)
                return;

            target.DOKill(complete: true);
            target.DOPunchScale(Vector3.one * strength, duration, 6, 0.6f).SetLink(target.gameObject);
        }

        /// <summary>
        /// Apparition depuis rien (coche, cadeau...) : l'objet grandit de 0 à sa taille avec un rebond marqué et un petit
        /// tour, après <paramref name="delay"/> secondes.
        /// </summary>
        public static void Spawn(Transform target, float duration = 0.35f, float delay = 0f)
        {
            if (target == null)
                return;

            target.DOKill(complete: true);
            if (duration <= 0f)
                return;

            Vector3 scale = target.localScale;
            Quaternion rotation = target.localRotation;
            target.localScale = Vector3.zero;
            target.localRotation = rotation * Quaternion.Euler(0f, 0f, -25f);
            DOTween.Sequence()
                .Append(target.DOScale(scale, duration).SetEase(Ease.OutBack, 2.2f))
                .Join(target.DOLocalRotateQuaternion(rotation, duration).SetEase(Ease.OutBack))
                .SetDelay(delay)
                .SetLink(target.gameObject)
                .SetTarget(target);
        }

        /// <summary>Disparition : l'objet rapetisse jusqu'à 0 puis est caché (et remis à sa taille pour la prochaine fois).</summary>
        public static Tween Vanish(Transform target, float duration = 0.25f)
        {
            if (target == null)
                return null;

            target.DOKill(complete: true);
            Vector3 scale = target.localScale;
            return target.DOScale(0f, duration).SetEase(Ease.InBack).SetLink(target.gameObject)
                .OnComplete(() =>
                {
                    target.gameObject.SetActive(false);
                    target.localScale = scale;
                });
        }

        /// <summary>Met en avant une fiche : elle pulse quelques fois.</summary>
        public static void Highlight(Transform target)
        {
            if (target == null)
                return;

            target.DOKill(complete: true);
            target.DOPunchScale(Vector3.one * 0.06f, 0.7f, 3, 0.5f).SetLoops(4).SetDelay(0.15f).SetLink(target.gameObject);
        }
    }
}
