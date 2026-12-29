using UnityEngine;
using UnityEngine.EventSystems;

namespace FlipStrike
{
    /// <summary>
    /// Simulates physical bottle landings using left-clicks.
    /// Attached to a full-screen transparent raycast catcher inside the main Canvas.
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public class FlipInputHandler : MonoBehaviour, IPointerDownHandler
    {
        [SerializeField] private FlipStrikeManager gameManager;
        [SerializeField] private TargetDrift target;
        [SerializeField] private RectTransform playfieldRect;

        private void Awake()
        {
            if (playfieldRect == null) playfieldRect = GetComponent<RectTransform>();
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (eventData.button != PointerEventData.InputButton.Left) return;
            if (gameManager == null || gameManager.State != GameState.Playing) return;

            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(
                playfieldRect,
                eventData.position,
                eventData.pressEventCamera,
                out Vector2 localPoint))
            {
                if (target != null && target.ContainsLocalPoint(localPoint))
                {
                    gameManager.RegisterHit(localPoint);
                }
                else
                {
                    gameManager.RegisterMiss(localPoint);
                }
            }
        }
    }
}
