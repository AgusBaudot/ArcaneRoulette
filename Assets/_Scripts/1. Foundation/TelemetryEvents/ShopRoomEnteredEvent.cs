namespace Foundation
{
    public readonly struct ShopRoomEnteredEvent
    {
        public readonly int RoomIndex;
        public readonly int CrystalBalance;

        public ShopRoomEnteredEvent(int roomIndex, int crystalBalance)
        {
            RoomIndex = roomIndex;
            CrystalBalance = crystalBalance;
        }
    }
}