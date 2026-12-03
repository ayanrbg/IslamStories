using UnityEngine;

namespace FairyTales.Lessons.Stage
{
    /// <summary>
    /// One live hero: the body picture and the face overlays painted over it (closed eyes,
    /// closed and half-open mouth; the wide-open mouth is the body itself). Rects are in body
    /// pixels with a top-left origin, as Tools/art/face.js writes them to rig.json.
    /// Made by CharacterArtImporter from Design/Characters/&lt;name&gt;.
    /// </summary>
    public class CharacterArt : ScriptableObject
    {
        public Sprite body;
        public Vector2Int bodySize;

        public Sprite eyesClosed;
        public RectInt eyesClosedRect;

        public Sprite mouthClosed;
        public RectInt mouthClosedRect;

        public Sprite mouthMid;
        public RectInt mouthMidRect;

        /// <summary>Eyes and mouth together: where to point a speech bubble or a hint.</summary>
        public RectInt faceRect;

        public float Aspect => bodySize.y > 0 ? (float)bodySize.x / bodySize.y : 1f;

        /// <summary>A body-pixel rect as normalized anchors inside the body (bottom-left origin).</summary>
        public (Vector2 min, Vector2 max) Anchors(RectInt r)
        {
            float w = bodySize.x, h = bodySize.y;
            return (new Vector2(r.x / w, 1f - (r.y + r.height) / h), new Vector2((r.x + r.width) / w, 1f - r.y / h));
        }
    }
}
