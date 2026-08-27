using System.Linq;
using MPAPI;
using MPAPI.Interfaces;

namespace Newspaper.MP
{
    public class MPIntegrationImpl : Newspaper.INewspaperMPIntegration
    {
        int[] _assignments = System.Array.Empty<int>();
        readonly System.Collections.Generic.HashSet<int> _reportedThisSession = new System.Collections.Generic.HashSet<int>();
        bool _hooked;

        public bool IsMultiplayerActive
        {
            get
            {
                if (!MultiplayerAPI.IsMultiplayerLoaded)
                    return false;

                var instance = MultiplayerAPI.Instance;
                return instance != null && instance.IsConnected;
            }
        }

        public bool IsHost
        {
            get
            {
                if (!IsMultiplayerActive)
                    return true;

                var instance = MultiplayerAPI.Instance;
                return instance == null || instance.IsHost;
            }
        }

        public bool IsClient
        {
            get
            {
                if (!IsMultiplayerActive)
                    return false;

                var instance = MultiplayerAPI.Instance;
                return instance != null && !instance.IsHost;
            }
        }

        public void Initialise()
        {
            if (_hooked)
                return;
            _hooked = true;

            MultiplayerAPI.ServerStarted += OnServerStarted;
            MultiplayerAPI.ServerStopped += OnServerStopped;
            MultiplayerAPI.ClientStarted += OnClientStarted;
            MultiplayerAPI.ClientStopped += OnClientStopped;

            var server = MultiplayerAPI.Server;
            if (server != null)
                OnServerStarted(server);

            var client = MultiplayerAPI.Client;
            if (client != null)
                OnClientStarted(client);
        }

        public void Shutdown()
        {
            if (!_hooked)
                return;
            _hooked = false;

            MultiplayerAPI.ServerStarted -= OnServerStarted;
            MultiplayerAPI.ServerStopped -= OnServerStopped;
            MultiplayerAPI.ClientStarted -= OnClientStarted;
            MultiplayerAPI.ClientStopped -= OnClientStopped;

            UnhookServer();
            _assignments = System.Array.Empty<int>();
            _reportedThisSession.Clear();
        }

        public int? GetNewsNumberForStation(string stationName)
        {
            if (string.IsNullOrEmpty(stationName))
                return null;

            if (IsHost && _assignments.Length == 0)
                RegenerateAssignments();

            var stationOrder = Newspaper.StationUtil.GetOrderedStationNames();
            int index = stationOrder.IndexOf(stationName);
            if (index < 0 || index >= _assignments.Length)
                return null;

            return _assignments[index];
        }

        public void ReportStationRead(string stationName)
        {
            int? number = GetNewsNumberForStation(stationName);
            if (!number.HasValue)
                return;

            if (!_reportedThisSession.Add(number.Value))
                return;

            if (IsHost)
            {
                MPNewsStore.ReportRead(number.Value);
            }
            else
            {
                var client = MultiplayerAPI.Client;
                client?.SendPacketToServer(new NewsReadPacket { Number = number.Value });
            }
        }

        void RegenerateAssignments()
        {
            _assignments = MPNewsStore.EnsureSessionAssignments().ToArray();
            _reportedThisSession.Clear();
        }

        void OnServerStarted(IServer server)
        {
            server.RegisterPacket<NewsReadPacket>(HandleNewsRead);
            server.OnPlayerReady += OnPlayerReady;

            RegenerateAssignments();
        }

        void OnServerStopped()
        {
            UnhookServer();
        }

        void UnhookServer()
        {
            var server = MultiplayerAPI.Server;
            if (server != null)
                server.OnPlayerReady -= OnPlayerReady;
        }

        void OnPlayerReady(IPlayer player)
        {
            if (_assignments.Length == 0)
                RegenerateAssignments();

            var server = MultiplayerAPI.Server;
            server?.SendPacketToPlayer(new NewsAssignmentsPacket { Numbers = _assignments }, player);
        }

        void HandleNewsRead(NewsReadPacket packet, IPlayer sender)
        {
            if (!_reportedThisSession.Add(packet.Number))
                return;

            MPNewsStore.ReportRead(packet.Number);
        }

        void OnClientStarted(IClient client)
        {
            client.RegisterPacket<NewsAssignmentsPacket>(HandleAssignmentsReceived);
        }

        void OnClientStopped()
        {
            _assignments = System.Array.Empty<int>();
            _reportedThisSession.Clear();
        }

        void HandleAssignmentsReceived(NewsAssignmentsPacket packet)
        {
            _assignments = packet.Numbers ?? System.Array.Empty<int>();
            _reportedThisSession.Clear();
        }
    }
}