using UnityEngine;

namespace HollowLaws.Game.Presentation
{
    /// <summary>
    /// The sim walks her through doorways; a shut door must not be walked through. When she reaches one, it is thrown
    /// open in front of her (with its sound): the door's state follows her, never the other way round, so nothing about
    /// where she goes changes. A door slamming open somewhere in the dark is also one of the best sounds in the game.
    /// </summary>
    public sealed class MatronDoors : MonoBehaviour
    {
        public float reach = 1.3f;

        private void Update()
        {
            var p = transform.position;
            foreach (var d in DoorView.All)
            {
                if (d.IsOpen || d.Moving || d.locked) continue;
                var c = d.Centre;
                if (Mathf.Abs(c.y - 1.1f - p.y) > 1.5f) continue;              // another floor
                c.y = p.y;
                if ((c - p).sqrMagnitude < reach * reach) d.Use();
            }
        }
    }
}
