namespace Newspaper
{
    public interface INewspaperMPIntegration
    {
        bool IsMultiplayerActive { get; }
        bool IsHost { get; }
        bool IsClient { get; }

        int? GetNewsNumberForStation(string stationName);
        void ReportStationRead(string stationName);

        void Initialise();
        void Shutdown();
    }
}