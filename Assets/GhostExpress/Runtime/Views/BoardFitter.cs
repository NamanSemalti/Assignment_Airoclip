using UnityEngine;

namespace GhostExpress
{
    /// <summary>Scales the fixed-size board uniformly to fit whatever space the HUD leaves.</summary>
    public sealed class BoardFitter : MonoBehaviour
    {
        public RectTransform Content { get; set; }

        void LateUpdate()
        {
            if (Content == null) return;
            var room = ((RectTransform)transform).rect.size;
            var scale = Mathf.Min(room.x / BoardLayout.Width, room.y / BoardLayout.Height);
            if (scale > 0f && !Mathf.Approximately(Content.localScale.x, scale)) Content.localScale = new Vector3(scale, scale, 1f);
        }
    }
}
