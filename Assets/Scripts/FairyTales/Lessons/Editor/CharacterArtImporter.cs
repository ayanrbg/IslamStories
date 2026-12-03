using System.IO;
using FairyTales.Lessons.Stage;
using UnityEditor;
using UnityEngine;

namespace FairyTales.Lessons.EditorTools
{
    /// <summary>
    /// Turns a hero exported by Tools/art (body + face overlays + rig.json) into a
    /// <see cref="CharacterArt"/> asset. Expected files in Assets/UI/Lessons/Art/Characters/&lt;Name&gt;/:
    /// &lt;name&gt;_body.png, &lt;name&gt;_eyes_closed.png, &lt;name&gt;_mouth_closed.png, &lt;name&gt;_mouth_mid.png,
    /// &lt;name&gt;_rig.json. Sources live in Design/Characters/&lt;name&gt; (face.js writes rig/).
    /// </summary>
    internal static class CharacterArtImporter
    {
        public const string Root = "Assets/UI/Lessons/Art/Characters";

        [System.Serializable]
        private class RigJson { public int[] body, eyesClosed, mouthClosed, mouthMid, mouthOpen, face; }

        [System.Serializable]
        private class PartJson { public string name; public int[] rect, pivot; }

        [System.Serializable]
        private class PartsJson { public int[] body, front; public PartJson[] parts; }

        [MenuItem("Nooria/Art/Import Characters")]
        public static void ImportAll()
        {
            foreach (var dir in Directory.GetDirectories(Root))
                Import(Path.GetFileName(dir));
        }

        public static CharacterArt Import(string name)
        {
            string dir = $"{Root}/{name}", p = name.ToLowerInvariant();
            string rigPath = $"{dir}/{p}_rig.json";
            if (!File.Exists(rigPath)) { Debug.LogWarning($"[Characters] no {rigPath}"); return null; }
            var rig = JsonUtility.FromJson<RigJson>(File.ReadAllText(rigPath));

            var art = AssetDatabase.LoadAssetAtPath<CharacterArt>($"{dir}/{name}.asset");
            if (art == null)
            {
                art = ScriptableObject.CreateInstance<CharacterArt>();
                AssetDatabase.CreateAsset(art, $"{dir}/{name}.asset");
            }
            art.body = Sprite($"{dir}/{p}_body.png", 2048);
            art.bodySize = new Vector2Int(rig.body[0], rig.body[1]);
            art.eyesClosed = Sprite($"{dir}/{p}_eyes_closed.png", 512);
            art.eyesClosedRect = R(rig.eyesClosed);
            art.mouthClosed = Sprite($"{dir}/{p}_mouth_closed.png", 512);
            art.mouthClosedRect = R(rig.mouthClosed);
            art.mouthMid = Sprite($"{dir}/{p}_mouth_mid.png", 512);
            art.mouthMidRect = R(rig.mouthMid);
            art.faceRect = R(rig.face);
            bool hasOpen = rig.mouthOpen is { Length: 4 } && File.Exists($"{dir}/{p}_mouth_open.png");
            art.mouthOpen = hasOpen ? Sprite($"{dir}/{p}_mouth_open.png", 512) : null;
            art.mouthOpenRect = hasOpen ? R(rig.mouthOpen) : default;

            // Optional cut-out parts (Tools/art/parts.js): arms and the front layer.
            string partsPath = $"{dir}/{p}_parts.json";
            if (File.Exists(partsPath))
            {
                var pj = JsonUtility.FromJson<PartsJson>(File.ReadAllText(partsPath));
                var limbs = new System.Collections.Generic.List<CharacterArt.Limb>();
                foreach (var part in pj.parts)
                    limbs.Add(new CharacterArt.Limb
                    {
                        name = part.name,
                        sprite = Sprite($"{dir}/{p}_{part.name}.png", 1024),
                        rect = R(part.rect),
                        pivot = new Vector2Int(part.pivot[0], part.pivot[1]),
                    });
                art.limbs = limbs.ToArray();
                art.front = pj.front is { Length: 4 } ? Sprite($"{dir}/{p}_front.png", 1024) : null;
                art.frontRect = R(pj.front);
            }
            else
            {
                art.limbs = new CharacterArt.Limb[0];
                art.front = null;
            }
            EditorUtility.SetDirty(art);
            AssetDatabase.SaveAssets();
            Debug.Log($"[Characters] {name}: body {art.bodySize.x}x{art.bodySize.y}");
            return art;
        }

        private static RectInt R(int[] a) => a is { Length: 4 } ? new RectInt(a[0], a[1], a[2], a[3]) : default;

        /// <summary>Stage art import: single sprite, no mipmaps, high-quality compression, reimport only on change.</summary>
        public static Sprite Sprite(string path, int maxSize)
        {
            var ti = AssetImporter.GetAtPath(path) as TextureImporter;
            if (ti == null) { Debug.LogWarning($"[Characters] missing {path}"); return null; }
            bool dirty = ti.textureType != TextureImporterType.Sprite || ti.spriteImportMode != SpriteImportMode.Single
                         || ti.mipmapEnabled || !ti.alphaIsTransparency || ti.maxTextureSize != maxSize
                         || ti.textureCompression != TextureImporterCompression.CompressedHQ;
            if (dirty)
            {
                ti.textureType = TextureImporterType.Sprite;
                ti.spriteImportMode = SpriteImportMode.Single;
                ti.mipmapEnabled = false;
                ti.alphaIsTransparency = true;
                ti.maxTextureSize = maxSize;
                ti.textureCompression = TextureImporterCompression.CompressedHQ;
                ti.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }
    }
}
