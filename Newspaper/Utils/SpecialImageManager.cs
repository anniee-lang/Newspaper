using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Newspaper
{
    public static class SpecialImageManager
    {
        [Serializable]
        private class TriggeredData
        {
            public List<string> TriggeredKeys = new List<string>();
        }

        private static string _specialFolder;
        private static string _triggeredFilePath;
        private static HashSet<string> _triggeredKeys = new HashSet<string>();
        private static int _demoSequenceIndex;

        public static void Initialize(string specialFolder)
        {
            _specialFolder = specialFolder;

            if (!Directory.Exists(_specialFolder))
                Directory.CreateDirectory(_specialFolder);

            var parent = Directory.GetParent(_specialFolder);
            _triggeredFilePath = Path.Combine(parent != null ? parent.FullName : _specialFolder, "specialTriggered.json");

            LoadTriggered();
        }

        private static void LoadTriggered()
        {
            if (!File.Exists(_triggeredFilePath))
                return;

            try
            {
                string json = File.ReadAllText(_triggeredFilePath);
                var data = JsonUtility.FromJson<TriggeredData>(json);
                if (data != null && data.TriggeredKeys != null)
                    _triggeredKeys = new HashSet<string>(data.TriggeredKeys);
            }
            catch
            {
                _triggeredKeys = new HashSet<string>();
            }
        }

        private static void SaveTriggered()
        {
            try
            {
                var data = new TriggeredData { TriggeredKeys = new List<string>(_triggeredKeys) };
                File.WriteAllText(_triggeredFilePath, JsonUtility.ToJson(data));
            }
            catch
            {
            }
        }

        public static Texture2D TryGetSpecialTexture()
        {
            DateTime today = DateTime.Now.Date;
            int year = today.Year;
            DateTime christmas = new DateTime(year, 12, 25);
            int daysBeforeChristmas = (christmas - today).Days;

            if (today.Month == 1 && today.Day == 25)
                return LoadSpecialImage("dvJan25");

            if (today.Month == 7 && today.Day == 1)
                return LoadSpecialImage("dvjul1");

            if (today.Month == 10 && today.Day == 31)
                return LoadSpecialImage("halloween");

            if (today.Month == 12 && today.Day == 25)
                return LoadSpecialImage("merryChristmas");

            if (today.Month == 1 && today.Day == 1)
                return LoadSpecialImage("newYear1");

            if (today.Month == 12 && today.Day == 31)
                return LoadSpecialImage("newYear31");


            if (daysBeforeChristmas <= 25 && daysBeforeChristmas > 20)
                return LoadOnceThisYear("paxTrainXmas1", year);

            if (daysBeforeChristmas <= 20 && daysBeforeChristmas > 15)
                return LoadOnceThisYear("fuggsXmas1", year);

            if (daysBeforeChristmas <= 15 && daysBeforeChristmas > 10)
                return LoadOnceThisYear("wizXmas1", year);

            if (daysBeforeChristmas <= 10 && daysBeforeChristmas > 5)
                return LoadOnceThisYear("fuggsXmas2", year);

            if (daysBeforeChristmas <= 5 && daysBeforeChristmas > 0)
                return LoadOnceThisYear("wizXmas2", year);

            return null;
        }

        public static Texture2D GetNextSequentialDemoTexture()
        {
            List<string> eligible = DemoLocator.GetEligibleStationAbbrevs();
            if (eligible.Count == 0)
                return null;

            if (_demoSequenceIndex >= eligible.Count)
                _demoSequenceIndex = 0;

            string abbrev = eligible[_demoSequenceIndex];
            _demoSequenceIndex++;

            return LoadSpecialImage(abbrev + "Demo");
        }

        public static void ResetDemoSequence()
        {
            _demoSequenceIndex = 0;
        }

        public static int GetDemoSequenceIndex()
        {
            return _demoSequenceIndex;
        }

        public static void SetDemoSequenceIndex(int index)
        {
            _demoSequenceIndex = index;
        }

        private static Texture2D LoadOnceThisYear(string fileBaseName, int year)
        {
            string key = fileBaseName + "_" + year;
            if (_triggeredKeys.Contains(key))
                return null;

            Texture2D tex = LoadSpecialImage(fileBaseName);
            if (tex == null)
                return null;

            _triggeredKeys.Add(key);
            SaveTriggered();
            return tex;
        }

        private static Texture2D LoadSpecialImage(string fileBaseName)
        {
            string[] extensions = { ".png", ".jpg", ".jpeg" };
            foreach (var ext in extensions)
            {
                string path = Path.Combine(_specialFolder, fileBaseName + ext);
                if (File.Exists(path))
                {
                    byte[] data = File.ReadAllBytes(path);
                    var tex = new Texture2D(2, 2, TextureFormat.RGBA32, mipChain: false);
                    if (tex.LoadImage(data))
                    {
                        tex.filterMode = FilterMode.Bilinear;
                        tex.wrapMode = TextureWrapMode.Clamp;
                        return tex;
                    }
                    UnityEngine.Object.Destroy(tex);
                }
            }
            return null;
        }
    }
}