using System;
using System.Collections.Generic;
using UnityEngine;

namespace DaoTriThuc.Presentation.Fx
{
    [Serializable]
    public sealed class FxEntry
    {
        public string Id;
        public GameObject Prefab;
        public AudioClip[] Clips = Array.Empty<AudioClip>();
        [Range(0f, 1f)] public float Volume = 1f;
        public bool Loop;
    }

    public sealed class FxCatalog : ScriptableObject
    {
        [SerializeField] private FxEntry[] entries = Array.Empty<FxEntry>();

        public IReadOnlyList<FxEntry> Entries => entries;

        public bool TryGet(string id, out FxEntry entry)
        {
            foreach (var candidate in entries)
            {
                if (candidate != null && string.Equals(candidate.Id, id, StringComparison.Ordinal))
                {
                    entry = candidate;
                    return true;
                }
            }

            entry = null;
            return false;
        }
    }
}
