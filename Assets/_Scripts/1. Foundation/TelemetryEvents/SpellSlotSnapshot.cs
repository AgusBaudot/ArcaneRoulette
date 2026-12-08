using System;
using System.Collections.Generic;

namespace Foundation
{
    [Serializable]
    public sealed class SpellSlotSnapshot
    {
        public int slotIndex;
        public int abilityRuneId = -1;
        public int elementRuneId = -1;
        public List<int> castRuneIds = new();
        public List<int> onHitRuneIds = new();
    }
}