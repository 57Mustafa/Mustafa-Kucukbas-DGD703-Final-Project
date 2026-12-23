using System;
using System.Collections.Generic;

namespace ScrollMatching
{
    [Serializable]
    public class LevelFile
    {
        public List<LevelDefinition> levels = new List<LevelDefinition>();
    }
}
