using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using UnityEngine;

namespace Newspaper
{
    public static class StationUtil
    {
        public static List<string> GetOrderedStationNames()
        {
            var names = new List<string>();
            foreach (var station in GetAllStations())
            {
                if (station != null)
                    names.Add(station.name);
            }
            names.Sort(System.StringComparer.Ordinal);
            return names;
        }

        static IEnumerable<StationController> GetAllStations()
        {
            try
            {
                var field = AccessTools.Field(typeof(StationController), "allStations");
                if (field != null)
                {
                    var list = field.GetValue(null);
                    if (list is IEnumerable<StationController> typed)
                        return typed;
                }
            }
            catch { }

            return Object.FindObjectsOfType<StationController>();
        }
    }
}