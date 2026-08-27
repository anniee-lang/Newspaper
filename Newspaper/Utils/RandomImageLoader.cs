using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace Newspaper
{
    public static class RandomImageLoader
    {
        [Serializable]
        private class SequenceData
        {
            public List<string> RemainingBag = new List<string>();
            public string LastServedFile;
            public int SpawnCounter;
            public int DemoSequenceIndex;
        }

        private static string _imagesFolder;
        private static string _sequenceFilePath;

        private static string[] _imageFileNames = Array.Empty<string>();
        private static readonly System.Random _rng = new System.Random();
        private static readonly string[] _validExtensions = { ".png", ".jpg", ".jpeg" };

        private static List<string> _bag = new List<string>();
        private static string _lastServedFile;
        private static int _spawnCounter;

        public static void Initialize(string imagesFolder)
        {
            _imagesFolder = imagesFolder;

            if (!Directory.Exists(imagesFolder))
                Directory.CreateDirectory(imagesFolder);

            _imageFileNames = Directory.GetFiles(imagesFolder, "*.*", SearchOption.TopDirectoryOnly)
                .Where(f => _validExtensions.Contains(Path.GetExtension(f).ToLowerInvariant()))
                .Select(Path.GetFileName)
                .OrderBy(f => f, StringComparer.Ordinal)
                .ToArray();

            var parent = Directory.GetParent(imagesFolder);
            _sequenceFilePath = Path.Combine(parent != null ? parent.FullName : imagesFolder, "sequence.json");

            LoadOrInitBag();
        }

        private static void LoadOrInitBag()
        {
            if (File.Exists(_sequenceFilePath))
            {
                try
                {
                    string json = File.ReadAllText(_sequenceFilePath);
                    var data = JsonUtility.FromJson<SequenceData>(json);

                    if (data != null && data.RemainingBag != null)
                    {
                        var validSet = new HashSet<string>(_imageFileNames);
                        _bag = data.RemainingBag.Where(f => validSet.Contains(f)).ToList();
                        _lastServedFile = data.LastServedFile;
                        _spawnCounter = data.SpawnCounter;
                        SpecialImageManager.SetDemoSequenceIndex(data.DemoSequenceIndex);
                        return;
                    }
                }
                catch
                {
                }
            }

            _bag = new List<string>();
            _lastServedFile = null;
            _spawnCounter = 0;
        }

        private static void SaveBag()
        {
            try
            {
                var data = new SequenceData
                {
                    RemainingBag = _bag,
                    LastServedFile = _lastServedFile,
                    SpawnCounter = _spawnCounter,
                    DemoSequenceIndex = SpecialImageManager.GetDemoSequenceIndex()
                };
                File.WriteAllText(_sequenceFilePath, JsonUtility.ToJson(data));
            }
            catch
            {
            }
        }

        private static void RefillBag()
        {
            _bag = _imageFileNames.OrderBy(_ => _rng.Next()).ToList();

            if (_bag.Count > 1 && _bag[0] == _lastServedFile)
            {
                int swapIndex = _rng.Next(1, _bag.Count);
                (_bag[0], _bag[swapIndex]) = (_bag[swapIndex], _bag[0]);
            }

            _spawnCounter = 0;
            SpecialImageManager.ResetDemoSequence();
        }

        private static int GetDemoInterval()
        {
            if (Main.Settings.ShowDemonstratorNewsFirst)
                return 3;

            int totalNumberOfNews = _imageFileNames.Length;
            int totalEligibleDemos = DemoLocator.GetEligibleDemoCount();

            if (totalEligibleDemos <= 0)
                return 0;

            return totalNumberOfNews / (totalEligibleDemos * 2);
        }

        public static Texture2D GetRandomTexture()
        {
            Texture2D special = SpecialImageManager.TryGetSpecialTexture();
            if (special != null)
                return special;

            if (_imageFileNames.Length == 0)
                return null;

            if (_bag.Count == 0)
                RefillBag();

            Texture2D demoTex = null;
            if (Main.Settings != null && Main.Settings.ShowDemoLocations)
            {
                int interval = GetDemoInterval();
                if (_spawnCounter > 0 && interval > 0 && _spawnCounter % interval == 0)
                    demoTex = SpecialImageManager.GetNextSequentialDemoTexture();
            }

            _spawnCounter++;

            if (demoTex != null)
            {
                SaveBag();
                return demoTex;
            }

            if (_bag.Count == 0)
                return null;

            string fileName = _bag[0];
            _bag.RemoveAt(0);
            _lastServedFile = fileName;
            SaveBag();

            return LoadTextureFromFile(fileName);
        }

        public static int GetPoolCount() => _imageFileNames.Length;

        public static Texture2D GetTextureByNumber(int number)
        {
            int index = number - 1;
            if (index < 0 || index >= _imageFileNames.Length)
                return null;

            return LoadTextureFromFile(_imageFileNames[index]);
        }

        public static Texture2D GetPureRandomTexture()
        {
            if (_imageFileNames.Length == 0)
                return null;

            string fileName = _imageFileNames[_rng.Next(_imageFileNames.Length)];
            return LoadTextureFromFile(fileName);
        }

        private static Texture2D LoadTextureFromFile(string fileName)
        {
            string fullPath = Path.Combine(_imagesFolder, fileName);

            try
            {
                byte[] data = File.ReadAllBytes(fullPath);
                var tex = new Texture2D(2, 2, TextureFormat.RGBA32, mipChain: false);
                if (tex.LoadImage(data))
                {
                    tex.name = Path.GetFileNameWithoutExtension(fullPath);
                    tex.filterMode = FilterMode.Bilinear;
                    tex.wrapMode = TextureWrapMode.Clamp;
                    return tex;
                }
                UnityEngine.Object.Destroy(tex);
                return null;
            }
            catch
            {
                return null;
            }
        }
    }
}