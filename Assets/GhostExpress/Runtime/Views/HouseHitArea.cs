using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace GhostExpress
{
    /// <summary>The only raycast target on a house. Its size never depends on the artwork.</summary>
    public sealed class HouseHitArea : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerClickHandler
    {
        public string HouseId { get; private set; }
        Action<string> pressed, released, tapped;

        internal void Bind(string houseId, Action<string> onPress, Action<string> onRelease, Action<string> onTap)
        {
            HouseId = houseId;
            pressed = onPress;
            released = onRelease;
            tapped = onTap;
        }

        public void OnPointerDown(PointerEventData eventData) => pressed?.Invoke(HouseId);
        public void OnPointerUp(PointerEventData eventData) => released?.Invoke(HouseId);
        public void OnPointerClick(PointerEventData eventData) => tapped?.Invoke(HouseId);
    }
}
