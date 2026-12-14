using CozyGame.Gameplay.Audio;
using DG.Tweening;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CozyGame.Gameplay.UI
{
    /// <summary>Bouton qui grossit un peu au survol et rebondit au clic.</summary>
    public class UiButtonHover : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler
    {
        [Tooltip("Agrandissement au survol (1 = taille normale).")]
        [SerializeField, Min(1f)] private float hoverScale = 1.08f;
        [SerializeField, Min(0f)] private float duration = 0.12f;

        private Vector3 baseScale;

        private void Awake() => baseScale = transform.localScale;

        private void OnDisable()
        {
            transform.DOKill();
            transform.localScale = baseScale;
        }

        public void OnPointerEnter(PointerEventData eventData) => ScaleTo(baseScale * hoverScale);

        public void OnPointerExit(PointerEventData eventData) => ScaleTo(baseScale);

        public void OnPointerClick(PointerEventData eventData)
        {
            if (!TryGetComponent(out Selectable selectable) || selectable.IsInteractable())
                GameAudio.Play(GameAudio.Sounds.ButtonClick);

            transform.DOKill();
            transform.localScale = baseScale;
            transform.DOPunchScale(baseScale * 0.12f, 0.25f, 6, 0.6f).SetLink(gameObject);
        }

        private void ScaleTo(Vector3 scale)
        {
            transform.DOKill();
            transform.DOScale(scale, duration).SetEase(Ease.OutQuad).SetLink(gameObject);
        }
    }
}
