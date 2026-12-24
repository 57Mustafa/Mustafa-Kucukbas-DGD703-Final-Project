using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace ScrollMatching
{
    /// <summary>Calls OnTap when the dark area itself is tapped (not a card or button on top of it). Used to close cards with a tap outside.</summary>
    public class TapCatcher : MonoBehaviour, IPointerClickHandler
    {
        public Action OnTap;

        public void OnPointerClick(PointerEventData e)
        {
            if (e.pointerCurrentRaycast.gameObject == gameObject) OnTap?.Invoke();
        }
    }
}
