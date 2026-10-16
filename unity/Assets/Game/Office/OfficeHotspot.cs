using UnityEngine;

namespace HollowLaws.Game.Office
{
    /// <summary>Something in the office you can tap (it needs a collider): the case board, the cabinet, the lamp, the desk phone, the paper.</summary>
    public sealed class OfficeHotspot : MonoBehaviour
    {
        public enum Kind { Board, Cabinet, Lamp, Phone, Newspaper }
        public Kind kind;
    }
}
