using System;

namespace Towline.Persistence
{
    /// <summary>One remembered number, as it is written to the file.</summary>
    [Serializable]
    public struct SaveEntry
    {
        public string key;
        public int value;
    }
}
