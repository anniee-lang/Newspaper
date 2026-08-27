using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using UnityEngine;

namespace Newspaper.MP
{
    public static class MPNewsStore
    {
        const long SessionLifetimeTicks = TimeSpan.TicksPerHour * 24;

        static string _path;
        static MPNewsData _data;
        static readonly System.Random _rng = new System.Random();

        static string Path_ => _path ?? (_path = System.IO.Path.Combine(Newspaper.Main.ModEntry.Path, "mpNews.json"));

        public static List<int> EnsureSessionAssignments()
        {
            Load();

            bool expired = _data.SessionAssignments.Count == 0
                || DateTime.UtcNow.Ticks - _data.SessionStartTicks > SessionLifetimeTicks;

            if (expired)
            {
                _data.SessionAssignments = GenerateAssignments();
                _data.SessionStartTicks = DateTime.UtcNow.Ticks;
                Save();
            }

            return _data.SessionAssignments;
        }

        public static void ReportRead(int number)
        {
            Load();

            var entry = _data.Weights.FirstOrDefault(w => w.Number == number);
            if (entry == null)
            {
                entry = new NewsWeightEntry { Number = number, Weight = 0 };
                _data.Weights.Add(entry);
            }

            entry.Weight++;
            Save();
        }

        static List<int> GenerateAssignments()
        {
            int poolCount = Newspaper.RandomImageLoader.GetPoolCount();
            int needed = Newspaper.StationUtil.GetOrderedStationNames().Count;

            if (poolCount == 0 || needed == 0)
                return new List<int>();

            var weightOf = new Dictionary<int, int>();
            foreach (var w in _data.Weights)
                weightOf[w.Number] = w.Weight;

            var pool = Enumerable.Range(1, poolCount)
                .OrderBy(n => weightOf.TryGetValue(n, out int w) ? w : 0)
                .ThenBy(_ => _rng.Next())
                .ToList();

            var result = new List<int>();
            for (int i = 0; i < needed; i++)
                result.Add(pool[i % pool.Count]);

            return result;
        }

        static void Load()
        {
            if (_data != null)
                return;

            if (File.Exists(Path_))
            {
                try
                {
                    string json = File.ReadAllText(Path_);
                    _data = JsonUtility.FromJson<MPNewsData>(json);
                }
                catch
                {
                    _data = null;
                }
            }

            if (_data == null)
                _data = new MPNewsData();
        }

        static void Save()
        {
            try
            {
                File.WriteAllText(Path_, JsonUtility.ToJson(_data));
            }
            catch (Exception ex)
            {
                
            }
        }
    }
}