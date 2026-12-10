namespace Foundation
{
    public readonly struct ShopRerollEvent
    {
        public readonly int RoomIndex;

        public ShopRerollEvent(int roomIndex)
        {
            RoomIndex = roomIndex;
        }
    }
}