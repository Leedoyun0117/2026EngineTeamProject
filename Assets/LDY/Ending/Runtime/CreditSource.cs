using System;
using System.Collections.Generic;
using LDY.Ending.Core;
using UnityEngine;

namespace LDY.Ending {
    // 크레딧 내용 모으기. CreditData(LDY.Script, asmdef 없는 기본 어셈블리 소속)는 타입으로 참조할 수 없어서
    // JsonUtility로 직렬화한 필드(entries[].role, entries[].names)를 같은 이름의 미러 클래스로 읽는다. 원본은 읽기만 한다.
    internal static class CreditSource {
        [Serializable]
        internal sealed class DataMirror {
            public EntryMirror[] entries;
        }

        [Serializable]
        internal sealed class EntryMirror {
            public string role;
            public string[] names;
        }

        public static List<CreditLine> Build(EndingSettings settings) {
            var script = settings.script;
            var team = ReadTeam(settings.creditData);
            if (team.Count == 0)
                Debug.LogWarning("[Credits] CreditData가 비었거나 연결되지 않았다(EndingSettings.creditData). 추가 항목만 보인다.");
            return CreditsContent.Build(script != null ? script.creditsTitle : null, team, Extras(script),
                script != null ? script.thanksLine : null);
        }

        public static List<CreditBlock> ReadTeam(ScriptableObject data) {
            var blocks = new List<CreditBlock>();
            if (data == null) return blocks;
            DataMirror mirror;
            try {
                mirror = JsonUtility.FromJson<DataMirror>(JsonUtility.ToJson(data));
            }
            catch (Exception e) {
                Debug.LogWarning("[Credits] " + data.name + "을(를) 읽지 못했다: " + e.Message);
                return blocks;
            }

            if (mirror?.entries == null) return blocks;
            foreach (var entry in mirror.entries)
                if (entry != null)
                    blocks.Add(new CreditBlock(entry.role, entry.names));
            return blocks;
        }

        private static List<CreditBlock> Extras(EndingScript script) {
            var blocks = new List<CreditBlock>();
            if (script == null || script.extraCredits == null) return blocks;
            foreach (var extra in script.extraCredits)
                if (extra != null)
                    blocks.Add(new CreditBlock(extra.role, extra.lines));
            return blocks;
        }
    }
}
