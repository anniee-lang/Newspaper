using MPAPI.Interfaces.Packets;

namespace Newspaper.MP
{
    public class NewsAssignmentsPacket : IPacket
    {
        public int[] Numbers { get; set; }
    }

    public class NewsReadPacket : IPacket
    {
        public int Number { get; set; }
    }
}