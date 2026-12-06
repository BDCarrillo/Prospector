using Prospector2;
using ProtoBuf;
using Sandbox.ModAPI;
using System;
using System.Collections.Generic;

namespace FlightVector.Data.Scripts.Prospector.Helpers
{
    public class NetworkingFilter
    {
        public readonly ushort PacketId;
        public static Session session;

        public NetworkingFilter(ushort packetId)
        {
            PacketId = packetId;
        }

        public void Register(Session s)
        {
            session = s;
            MyAPIGateway.Multiplayer.RegisterSecureMessageHandler(PacketId, ReceivedPacket);
        }

        public void Unregister()
        {
            MyAPIGateway.Multiplayer.UnregisterSecureMessageHandler(PacketId, ReceivedPacket);
        }

        private void ReceivedPacket(ushort id, byte[] rawData, ulong recipient, bool reliable)
        {
            try
            {
                    //MyAPIGateway.Utilities.ShowNotification($"REC: {rawData.Length}", 1000);
                    if (rawData.Length <= 2)
                        return; // invalid packet

                    var packet = MyAPIGateway.Utilities.SerializeFromBinary<PacketGameState>(rawData);
                    //MyAPIGateway.Utilities.ShowNotification($"RECDATA: {(packet.validAsteroidIds != null ? packet.validAsteroidIds.Count : 0)} : {(packet.invalidAsteroidIds != null ? packet.invalidAsteroidIds.Count : 0)}", 1000);
                    packet.Received(session);

                    //VRage.Utils.MyLog.Default.WriteLineAndConsole($"RECDATA: {(packet.validAsteroidIds != null ? packet.validAsteroidIds.Count : 0)} : {(packet.invalidAsteroidIds != null ? packet.invalidAsteroidIds.Count : 0)}");
            }
            catch (Exception e)
            {

            }
        }
    }

    [ProtoContract(UseProtoMembersOnly = true)]
    public class PacketGameState
    {
        [ProtoMember(1)]
        public List<long> validAsteroidIds;
        [ProtoMember(2)]
        public List<long> invalidAsteroidIds;

        public PacketGameState() { }

        public PacketGameState(List<long> validAsteroidIds, List<long> invalidAsteroidIds)
        {
            this.validAsteroidIds = validAsteroidIds;
            this.invalidAsteroidIds = invalidAsteroidIds;
        }

        public void Received(Session s)
        {
            s.Filter(invalidAsteroidIds);
        }
    }
}
