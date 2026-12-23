using System;

namespace ScrollMatching
{
    [Serializable]
    public class GoalDef
    {
        public int kind;    // GoalKind
        public int type;    // item type for CollectType
        public int count;
    }
}
