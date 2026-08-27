// This file contains code adapted from:
// - DvMod-DemoLocos by Bacucysone (MIT License)
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using DV.LocoRestoration;
using DV.OriginShift;
using DV.ThingTypes;
using HarmonyLib;
using UnityEngine;
using static DV.LocoRestoration.LocoRestorationController;

namespace Newspaper
{
    [Serializable]
    public class DemoData
    {
        public string LocoName;
        public int Status;
        public string ClosestStation;
    }

    [Serializable]
    public class DemoDataCollection
    {
        public string GeneratedAt;
        public int Count;
        public List<DemoData> Demonstrators = new List<DemoData>();
    }

    public static class DemoLocator
    {
        private static DemoDataCollection _lastGenerated;

        private static string GetJsonPath()
        {
            string dllFolder = Path.GetDirectoryName(typeof(DemoLocator).Assembly.Location);
            return Path.Combine(dllFolder, "demoSpoiler.json");
        }

        public static void GenerateDemonstratorJson()
        {
            try
            {
                var collection = new DemoDataCollection();
                collection.GeneratedAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");

                if (LocoRestorationController.allLocoRestorationControllers == null)
                {
                    SaveJson(collection);
                    _lastGenerated = collection;
                    return;
                }

                foreach (LocoRestorationController controller in LocoRestorationController.allLocoRestorationControllers)
                {
                    if (controller == null)
                        continue;

                    TrainCar loco = Traverse.Create(controller).Field("loco").GetValue<TrainCar>();
                    if (loco == null)
                        continue;

                    Vector3 position = OriginShift.AbsolutePosition(loco.transform);
                    RestorationState state = controller.State;

                    var data = new DemoData
                    {
                        LocoName = GetModelLoco(loco),
                        Status = (int)state,
                        ClosestStation = GetClosestStationName(position)
                    };

                    collection.Demonstrators.Add(data);
                }

                collection.Count = collection.Demonstrators.Count;
                SaveJson(collection);
                _lastGenerated = collection;
            }
            catch (Exception e)
            {
                Debug.LogError($"[DemoLocator] Error generating demonstratorSpoiler.JSON: {e}");
            }
        }

        public static int GetEligibleDemoCount()
        {
            if (_lastGenerated == null || _lastGenerated.Demonstrators == null)
                return 0;

            int count = 0;
            foreach (var d in _lastGenerated.Demonstrators)
            {
                if (d.Status < 3 && !string.IsNullOrEmpty(d.ClosestStation))
                    count++;
            }
            return count;
        }

        public static List<string> GetEligibleStationAbbrevs()
        {
            var list = new List<string>();

            if (_lastGenerated == null || _lastGenerated.Demonstrators == null)
                return list;

            foreach (var d in _lastGenerated.Demonstrators)
            {
                if (d.Status < 3 && !string.IsNullOrEmpty(d.ClosestStation))
                {
                    string station = d.ClosestStation;
                    const string prefix = "Station";
                    if (station.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                        station = station.Substring(prefix.Length);

                    list.Add(station.ToLowerInvariant());
                }
            }

            return list;
        }

        private static void SaveJson(DemoDataCollection collection)
        {
            try
            {
                StringBuilder sb = new StringBuilder();
                sb.AppendLine("{");
                sb.AppendLine($"  \"GeneratedAt\": \"{collection.GeneratedAt}\",");
                sb.AppendLine($"  \"Count\": {collection.Count},");
                sb.AppendLine("  \"Demonstrators\": [");

                for (int i = 0; i < collection.Demonstrators.Count; i++)
                {
                    var d = collection.Demonstrators[i];
                    sb.AppendLine("    {");
                    sb.AppendLine($"      \"LocoName\": \"{d.LocoName}\",");
                    sb.AppendLine($"      \"Status\": {d.Status},");
                    sb.AppendLine($"      \"ClosestStation\": \"{d.ClosestStation}\"");
                    sb.AppendLine("    }" + (i < collection.Demonstrators.Count - 1 ? "," : ""));
                }

                sb.AppendLine("  ]");
                sb.AppendLine("}");

                File.WriteAllText(GetJsonPath(), sb.ToString());
            }
            catch (Exception e)
            {
                //Debug.LogError($"[DemoLocator] Error saving JSON: {e}");
            }
        }

        private static string GetModelLoco(TrainCar tc)
        {
            switch ((int)tc.carType)
            {
                case 10: return "DE2";
                case 20: return "S282";
                case 25: return "S060";
                case 40: return "DE6";
                case 50: return "DH4";
                case 60: return "DM3";
                default: return "Other";
            }
        }

        private static string GetClosestStationName(Vector3 locoAbsolutePosition)
        {
            try
            {
                float closestDistSqr = float.MaxValue;
                string closestName = "Unknown";

                var stations = Traverse.Create(typeof(StationController))
                    .Field("allStations")
                    .GetValue<IEnumerable<StationController>>();

                if (stations == null)
                    stations = UnityEngine.Object.FindObjectsOfType<StationController>();

                if (stations == null)
                    return closestName;

                foreach (StationController station in stations)
                {
                    if (station == null)
                        continue;

                    Vector3 stationAbsolutePosition =
                        OriginShift.AbsolutePosition(station.transform);

                    float distSqr =
                        (stationAbsolutePosition - locoAbsolutePosition).sqrMagnitude;

                    if (distSqr < closestDistSqr)
                    {
                        closestDistSqr = distSqr;
                        closestName = station.name;
                    }
                }

                return closestName;
            }
            catch (Exception e)
            {
                //Debug.LogError($"[DemoLocator] Error finding closest station: {e}");
                return "Unknown";
            }
        }
    }
}