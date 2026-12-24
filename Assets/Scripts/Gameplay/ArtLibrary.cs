using System.Collections.Generic;
using UnityEngine;

namespace tmkoc.balldoormaze
{
    /// <summary>Every game sprite by file name (Assets/ImportedAssets/0GameAssets/RescueBall). Filled by the scene builder.</summary>
    public class ArtLibrary : MonoBehaviour
    {
        [SerializeField] private Sprite[] sprites;
        private Dictionary<string, Sprite> map;

        public Sprite Get(string key)
        {
            if (map == null)
            {
                map = new Dictionary<string, Sprite>();
                foreach (Sprite s in sprites) if (s != null) map[s.name] = s;
            }
            if (map.TryGetValue(key, out Sprite r)) return r;
            Debug.LogError("Missing sprite in ArtLibrary: " + key);
            return null;
        }
    }
}
