using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace FleetDuel.Presentation.Board
{
    /// <summary>Forwards pointer gestures on a ship to the placement screen, which owns the rules.</summary>
    public sealed class ShipDragHandler : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler, IPointerClickHandler, IPointerDownHandler
    {
        public Action<ShipView, PointerEventData> PointerDown;
        public Action<ShipView, PointerEventData> BeginDrag;
        public Action<ShipView, PointerEventData> Drag;
        public Action<ShipView, PointerEventData> EndDrag;
        public Action<ShipView> Click;

        private ShipView _view;

        private void Awake() => _view = GetComponent<ShipView>();

        public void OnPointerDown(PointerEventData eventData) => PointerDown?.Invoke(_view, eventData);

        public void OnBeginDrag(PointerEventData eventData) => BeginDrag?.Invoke(_view, eventData);

        public void OnDrag(PointerEventData eventData) => Drag?.Invoke(_view, eventData);

        public void OnEndDrag(PointerEventData eventData) => EndDrag?.Invoke(_view, eventData);

        public void OnPointerClick(PointerEventData eventData)
        {
            if (!eventData.dragging)
            {
                Click?.Invoke(_view);
            }
        }
    }
}
