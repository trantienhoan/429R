using UnityEngine;

namespace Game.Fun429
{
    [DisallowMultipleComponent]
    public sealed class EggNoteContact429 : MonoBehaviour
    {
        EggNotes429 pile;
        int index;
        internal void Bind(EggNotes429 owner, int slot)
        {
            pile = owner;
            index = slot;
        }

        void OnCollisionEnter(Collision hit)
        {
            if (pile != null) pile.Contact(index, hit);
        }
    }
}
