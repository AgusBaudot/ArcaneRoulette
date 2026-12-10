namespace Foundation
{
    public readonly struct ShopPurchaseEvent
    {
        public readonly int RoomIndex;

        public ShopPurchaseEvent(int roomIndex)
        {
            RoomIndex = roomIndex;
        }
    }
}