using MPAPI;

namespace Newspaper.MP
{
    public static class Bootstrap
    {
        public static void Initialize()
        {
            if (!MultiplayerAPI.IsMultiplayerLoaded)
                return;

            Newspaper.MPUtil.Register(new MPIntegrationImpl());
        }
    }
}