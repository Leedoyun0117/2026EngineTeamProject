using System;
using System.Collections.Generic;
using UnityEngine;

namespace LDY.FontsEditor {
    public sealed class PixelFontCatalog : ScriptableObject {
        [Serializable]
        public struct Entry {
            public string sourcePath;
            public int samplingPointSize;
            public string outputPath;
        }

        [SerializeField] private List<Entry> entries = new List<Entry>();

        public IReadOnlyList<Entry> Entries => entries;

        // outputPath 같은 항목 교체, 없으면 추가. 변경 여부 반환
        public bool Upsert(Entry entry) {
            var index = entries.FindIndex(e => e.outputPath == entry.outputPath);
            if (index < 0) {
                entries.Add(entry);
                return true;
            }

            if (entries[index].Equals(entry)) return false;
            entries[index] = entry;
            return true;
        }
    }
}
