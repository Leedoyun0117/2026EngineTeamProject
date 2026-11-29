using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

namespace LDY.TilesEditor {
    /// <summary>
    /// 룰타일 규칙 ↔ 스프라이트 시트 위치 매핑을 JSON으로 덤프한다 (읽기 전용 조사 도구).
    /// 쓰기는 프로젝트 루트의 _incoming/tiles/ 에만 한다. 에셋·씬·.meta는 수정하지 않는다.
    /// </summary>
    public static class RuleTileMappingDump {
        const string MenuPath = "LDY/Tiles/Dump Rule Tile Mapping";
        const string OutDir = "_incoming/tiles";
        const string GroundPath = "Assets/LDY/Tiles/Stage1/Stage1_Ground.asset";
        const string JjbPath = "Assets/JJB/Rule Tile/Stage1.asset";
        const string SheetPath = "Assets/LDY/Sprites/tileset_stage1.aseprite";
        const string ProbeScene = "Assets/LDY/Scenes/Imported/Stage1-1_1-1.unity";
        const int Cell = 40;

        const string CoordNote =
            "rect = Unity 기준(원점 왼쪽 아래, 패딩 포함 텍스처 픽셀). col/row = 원점 왼쪽 위 기준, 40px 단위, 패딩 제외 (0부터). " +
            "grid 문자열: 위/가운데/아래 줄, O=This, X=NotThis, ?=상관없음, *=자기 자신.";

        [Serializable] public class RectI { public int x, y, w, h; }
        [Serializable] public class SpriteInfo { public string name; public RectI rect; public int texW, texH, col, row; }
        [Serializable] public class NeighborInfo { public int x, y, value; public string valueName; }
        [Serializable] public class RuleInfo {
            public int index; public List<SpriteInfo> sprites = new List<SpriteInfo>();
            public int output; public string outputName; public int ruleTransform; public string ruleTransformName;
            public List<NeighborInfo> neighbors = new List<NeighborInfo>(); public string grid;
        }
        [Serializable] public class CountInfo { public string spriteName; public int count; }
        [Serializable] public class CellProbe { public string category; public int cellX, cellY; public string tileName; public SpriteInfo sprite; }
        [Serializable] public class ProbeInfo {
            public string scene; public string tilemap; public string error;
            public List<CellProbe> cells = new List<CellProbe>(); public List<CountInfo> spriteUsage = new List<CountInfo>();
        }
        [Serializable] public class Dump {
            public string note = CoordNote; public string assetPath; public string tileName;
            public SpriteInfo defaultSprite; public List<RuleInfo> rules = new List<RuleInfo>();
            public string sheetPath; public string importerType; public string importerDump;
            public List<SpriteInfo> sheetSprites = new List<SpriteInfo>();
            public ProbeInfo sceneProbe;
        }

        [MenuItem(MenuPath)]
        public static void Run() {
            string dir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", OutDir));
            Directory.CreateDirectory(dir);

            Write(dir, "ruletile_Stage1_Ground.json", Build(GroundPath, true));
            Write(dir, "ruletile_Stage1.json", Build(JjbPath, false));
            AssetDatabase.Refresh();
        }

        static void Write(string dir, string file, Dump d) {
            if (d == null) return;
            string p = Path.Combine(dir, file);
            File.WriteAllText(p, JsonUtility.ToJson(d, true));
            Debug.Log("[RuleTileDump] 기록: " + p);
        }

        static Dump Build(string path, bool probe) {
            var tile = AssetDatabase.LoadMainAssetAtPath(path);
            if (tile == null) { Debug.LogError("[RuleTileDump] 에셋 없음: " + path); return null; }

            var d = new Dump { assetPath = path, tileName = tile.name, sheetPath = SheetPath };
            var so = new SerializedObject(tile);

            var def = so.FindProperty("m_DefaultSprite");
            d.defaultSprite = Info(def != null ? def.objectReferenceValue as Sprite : null);

            var rules = so.FindProperty("m_TilingRules");
            for (int i = 0; rules != null && i < rules.arraySize; i++) d.rules.Add(ReadRule(rules.GetArrayElementAtIndex(i), i));

            var imp = AssetImporter.GetAtPath(SheetPath);
            if (imp != null) { d.importerType = imp.GetType().FullName; d.importerDump = EditorJsonUtility.ToJson(imp, true); }
            foreach (var s in AssetDatabase.LoadAllAssetRepresentationsAtPath(SheetPath).OfType<Sprite>()) d.sheetSprites.Add(Info(s));

            if (probe) d.sceneProbe = Probe();
            return d;
        }

        static RuleInfo ReadRule(SerializedProperty r, int index) {
            var info = new RuleInfo { index = index };
            var sprites = r.FindPropertyRelative("m_Sprites");
            for (int i = 0; sprites != null && i < sprites.arraySize; i++) info.sprites.Add(Info(sprites.GetArrayElementAtIndex(i).objectReferenceValue as Sprite));

            var output = r.FindPropertyRelative("m_Output");
            info.output = output != null ? output.intValue : -1;
            info.outputName = info.output == 0 ? "Single" : info.output == 1 ? "Random" : info.output == 2 ? "Animation" : "?";
            var xf = r.FindPropertyRelative("m_RuleTransform");
            info.ruleTransform = xf != null ? xf.intValue : -1;
            info.ruleTransformName = info.ruleTransform == 0 ? "Fixed" : info.ruleTransform == 1 ? "Rotated" : info.ruleTransform == 2 ? "MirrorX" : info.ruleTransform == 3 ? "MirrorY" : info.ruleTransform == 4 ? "MirrorXY" : "?";

            var vals = r.FindPropertyRelative("m_Neighbors");
            var pos = r.FindPropertyRelative("m_NeighborPositions");
            var cells = new Dictionary<Vector2Int, int>();
            int n = pos != null ? pos.arraySize : 0;
            for (int i = 0; i < n; i++) {
                var v = pos.GetArrayElementAtIndex(i).vector3IntValue;
                int val = (vals != null && i < vals.arraySize) ? vals.GetArrayElementAtIndex(i).intValue : 0; // 값 없으면 상관없음
                cells[new Vector2Int(v.x, v.y)] = val;
                info.neighbors.Add(new NeighborInfo { x = v.x, y = v.y, value = val, valueName = val == 1 ? "This" : val == 2 ? "NotThis" : "DontCare" });
            }
            var rows = new List<string>();
            for (int y = 1; y >= -1; y--) {
                string row = "";
                for (int x = -1; x <= 1; x++) {
                    if (x == 0 && y == 0) { row += "*"; continue; }
                    int val;
                    row += cells.TryGetValue(new Vector2Int(x, y), out val) ? (val == 1 ? "O" : val == 2 ? "X" : "?") : "?";
                }
                rows.Add(row);
            }
            info.grid = string.Join("/", rows);
            return info;
        }

        static SpriteInfo Info(Sprite s) {
            if (s == null) return new SpriteInfo { name = "None" };
            var r = s.rect; var tex = s.texture;
            int rx = Mathf.RoundToInt(r.x), ry = Mathf.RoundToInt(r.y), rw = Mathf.RoundToInt(r.width), rh = Mathf.RoundToInt(r.height);
            int th = tex.height;
            int padX = rx % Cell, padTop = (th - (ry + rh)) % Cell;
            return new SpriteInfo {
                name = s.name, rect = new RectI { x = rx, y = ry, w = rw, h = rh }, texW = tex.width, texH = th,
                col = (rx - padX) / Cell, row = (th - (ry + rh) - padTop) / Cell,
            };
        }

        static ProbeInfo Probe() {
            var info = new ProbeInfo { scene = ProbeScene };
            Scene sc = SceneManager.GetSceneByPath(ProbeScene);
            bool opened = false;
            if (!sc.isLoaded) {
                if (!File.Exists(Path.GetFullPath(Path.Combine(Application.dataPath, "..", ProbeScene)))) { info.error = "씬 파일 없음"; return info; }
                sc = EditorSceneManager.OpenScene(ProbeScene, OpenSceneMode.Additive);
                opened = true;
            }
            try {
                var maps = UnityEngine.Object.FindObjectsByType<Tilemap>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                    .Where(t => t.gameObject.scene == sc && t.name == "Ground").ToArray();
                if (maps.Length == 0) { info.error = "Ground Tilemap을 찾지 못함"; return info; }
                var tm = maps.OrderByDescending(t => t.GetUsedTilesCount()).First();
                info.tilemap = tm.name;

                var usage = new Dictionary<string, int>();
                var seen = new HashSet<string>();
                foreach (var cell in tm.cellBounds.allPositionsWithin) {
                    if (!tm.HasTile(cell)) continue;
                    var sp = tm.GetSprite(cell);
                    string sn = sp != null ? sp.name : "None";
                    int c; usage.TryGetValue(sn, out c); usage[sn] = c + 1;

                    bool up = tm.HasTile(cell + Vector3Int.up), down = tm.HasTile(cell + Vector3Int.down);
                    bool left = tm.HasTile(cell + Vector3Int.left), right = tm.HasTile(cell + Vector3Int.right);
                    string cat = null;
                    if (up && down && left && right) cat = "inner(사방 지형)";
                    else if (!up && down && left && right) cat = "top-edge(위 비어있음)";
                    else if (up && !down && left && right) cat = "bottom-edge(아래 비어있음)";
                    else if (up && down && !left && right) cat = "left-edge(왼쪽 비어있음)";
                    else if (up && down && left && !right) cat = "right-edge(오른쪽 비어있음)";
                    if (cat == null || !seen.Add(cat)) continue;
                    info.cells.Add(new CellProbe { category = cat, cellX = cell.x, cellY = cell.y, tileName = tm.GetTile(cell).name, sprite = Info(sp) });
                }
                foreach (var kv in usage.OrderByDescending(k => k.Value)) info.spriteUsage.Add(new CountInfo { spriteName = kv.Key, count = kv.Value });
            } finally {
                if (opened) EditorSceneManager.CloseScene(sc, true);
            }
            return info;
        }
    }
}
