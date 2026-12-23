using System;

namespace ScrollMatching
{
    [Serializable]
    public class QuestState
    {
        public string id;
        public int target;
        public int progress;
        public int reward;
        public bool claimed;
    }
}
