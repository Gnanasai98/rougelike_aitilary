using System;
using System.Collections.Generic;

namespace Towline.Persistence
{
    /// <summary>Everything in the save file.</summary>
    [Serializable]
    public sealed class SaveDocument
    {
        public int version = 1;
        public List<SaveEntry> entries = new List<SaveEntry>();
    }
}
