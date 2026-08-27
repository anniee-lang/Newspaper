using System;
using System.Collections.Generic;

namespace Newspaper.MP
{
    [Serializable]
    public class NewsWeightEntry
    {
        public int Number;
        public int Weight;
    }

    [Serializable]
    public class MPNewsData
    {
        public long SessionStartTicks;
        public List<int> SessionAssignments = new List<int>();
        public List<NewsWeightEntry> Weights = new List<NewsWeightEntry>();
    }
}