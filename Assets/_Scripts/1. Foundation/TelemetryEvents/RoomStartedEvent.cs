namespace Foundation
{
    public readonly struct RoomStartedEvent
    {
        public readonly int RoomIndex;
        public readonly string RoomType;
        public readonly int DestructiblesTotal;

        public RoomStartedEvent(int roomIndex, string roomType, int destructiblesTotal)
        {
            RoomIndex = roomIndex;
            RoomType = roomType;
            DestructiblesTotal = destructiblesTotal;
        }
    }
}