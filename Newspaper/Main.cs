using System.IO;
using HarmonyLib;
using UnityEngine;
using UnityModManagerNet;

namespace Newspaper
{
    public static class Main
    {
        public static UnityModManager.ModEntry ModEntry;
        public static Settings Settings = new Settings();

        public static bool Load(UnityModManager.ModEntry modEntry)
        {
            ModEntry = modEntry;
            Settings = UnityModManager.ModSettings.Load<Settings>(modEntry);

            RandomImageLoader.Initialize(Path.Combine(modEntry.Path, "Images"));
            SpecialImageManager.Initialize(Path.Combine(modEntry.Path, "Special"));

            var harmony = new Harmony(modEntry.Info.Id);
            harmony.PatchAll();

            MPUtil.LoadIntegration(modEntry);
            MPUtil.Initialise();

            modEntry.OnGUI = OnGUI;
            modEntry.OnSaveGUI = OnSaveGUI;
            modEntry.OnUpdate = OnUpdate;
            modEntry.OnUnload = OnUnload;

            return true;
        }

        static void OnGUI(UnityModManager.ModEntry modEntry)
        {
            Settings.Draw(modEntry);
        }

        static void OnSaveGUI(UnityModManager.ModEntry modEntry)
        {
            Settings.Save(modEntry);
        }

        static float _clientPollTimer;
        const float ClientPollInterval = 2f;

        static void OnUpdate(UnityModManager.ModEntry modEntry, float dt)
        {
            if (UnityEngine.Input.GetKeyDown(KeyCode.F8) && 1 == 2)
                ItemSpawnDebug.SpawnTestClipboard(modEntry);

            if (MPUtil.IsClient)
            {
                _clientPollTimer += dt;
                if (_clientPollTimer >= ClientPollInterval)
                {
                    _clientPollTimer = 0f;
                    ClientProximityCheck.Tick();
                }
            }
        }

        static bool OnUnload(UnityModManager.ModEntry modEntry)
        {
            MPUtil.Shutdown();
            return true;
        }
    }
}