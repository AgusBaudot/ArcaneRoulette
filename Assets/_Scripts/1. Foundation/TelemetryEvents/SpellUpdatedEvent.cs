using System.Collections.Generic;
using Foundation;

public readonly struct SpellUpdatedEvent
{
    public readonly int Floor;
    public readonly List<SpellSlotSnapshot> Slots;

    public SpellUpdatedEvent(int floor, List<SpellSlotSnapshot> slots)
    {
        Floor = floor;
        Slots = slots;
    }
}