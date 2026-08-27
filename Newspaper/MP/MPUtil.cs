using System;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEngine;
using UnityModManagerNet;

namespace Newspaper
{
    public static class MPUtil
    {
        const string MULTIPLAYER_MOD_ID = "Multiplayer";
        const string MPAPI_ASSEMBLY_NAME = "MultiplayerAPI";

        const string MP_INTEGRATION_DLL = "Newspaper.MP.dll";
        const string MP_INTEGRATION_BOOTSTRAP = "Newspaper.MP.Bootstrap";
        const string MP_INTEGRATION_INIT_METHOD = "Initialize";

        static INewspaperMPIntegration integration = new NoOpIntegration();

        public static bool IsMultiplayerActive => integration.IsMultiplayerActive;
        public static bool IsHost => integration.IsHost;
        public static bool IsClient => integration.IsClient;

        public static void Register(INewspaperMPIntegration impl)
        {
            integration = impl ?? throw new ArgumentNullException(nameof(impl));
        }

        public static void LoadIntegration(UnityModManager.ModEntry modEntry)
        {
            UnityModManager.ModEntry multiplayer = UnityModManager.FindMod(MULTIPLAYER_MOD_ID);
            var mpapiAssembly = AppDomain.CurrentDomain.GetAssemblies()
                .FirstOrDefault(a => a.GetName().Name == MPAPI_ASSEMBLY_NAME);

            var path = Path.Combine(modEntry.Path, MP_INTEGRATION_DLL);

            try
            {
                if (multiplayer?.Enabled != true || mpapiAssembly == null)
                    return;

                if (!File.Exists(path))
                    return;

                var mpAssembly = Assembly.LoadFile(path);
                var bootstrap = mpAssembly.GetType(MP_INTEGRATION_BOOTSTRAP);
                if (bootstrap == null)
                    return;

                var init = bootstrap.GetMethod(MP_INTEGRATION_INIT_METHOD, BindingFlags.Public | BindingFlags.Static);
                init?.Invoke(null, null);
            }
            catch (Exception ex)
            {
                Debug.Log($"[Newspaper] MP integration failed to load: {ex.Message}");
            }
        }

        public static int? GetNewsNumberForStation(string stationName) => integration.GetNewsNumberForStation(stationName);
        public static void ReportStationRead(string stationName) => integration.ReportStationRead(stationName);

        public static void Initialise() => integration.Initialise();
        public static void Shutdown() => integration.Shutdown();

        class NoOpIntegration : INewspaperMPIntegration
        {
            public bool IsMultiplayerActive => false;
            public bool IsHost => true;
            public bool IsClient => false;
            public int? GetNewsNumberForStation(string stationName) => null;
            public void ReportStationRead(string stationName) { }
            public void Initialise() { }
            public void Shutdown() { }
        }
    }
}