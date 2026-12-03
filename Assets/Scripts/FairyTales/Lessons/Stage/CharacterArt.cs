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

        [Tooltip("Only for heroes painted with a closed mouth; otherwise the body is the open mouth.")]
        public Sprite mouthOpen;
        public RectInt mouthOpenRect;

        /// <summary>Eyes and mouth together: where to point a speech bubble or a hint.</summary>
        public RectInt faceRect;

        /// <summary>A limb cut from the body (Tools/art/parts.js) that turns around a joint.</summary>
        [System.Serializable]
        public class Limb
        {
            public string name;      // arm_r = the hero's right arm (screen left), arm_l = screen right
            public Sprite sprite;
            public RectInt rect;     // body pixels, top-left origin
            public Vector2Int pivot; // the joint, body pixels
        }

        [Tooltip("Empty for a one-piece hero; then the body holds the arms.")]
        public Limb[] limbs = new Limb[0];

        /// <summary>Drawn over the limbs (the hijab over the shoulders), so the joints tuck under it.</summary>
        public Sprite front;
        public RectInt frontRect;

        /// <summary>The joint as a normalized pivot inside the limb's own rect (bottom-left origin).</summary>
        public static Vector2 PivotIn(Limb l) =>
            new((l.pivot.x - l.rect.x) / (float)l.rect.width, 1f - (l.pivot.y - l.rect.y) / (float)l.rect.height);

        public float Aspect => bodySize.y > 0 ? (float)bodySize.x / bodySize.y : 1f;

        /// <summary>A body-pixel rect as normalized anchors inside the body (bottom-left origin).</summary>
        public (Vector2 min, Vector2 max) Anchors(RectInt r)
        {
            float w = bodySize.x, h = bodySize.y;
            return (new Vector2(r.x / w, 1f - (r.y + r.height) / h), new Vector2((r.x + r.width) / w, 1f - r.y / h));
        }
    }
}
