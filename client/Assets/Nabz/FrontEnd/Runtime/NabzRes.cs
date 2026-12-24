using UnityEngine;

namespace Nabz.FrontEnd
{
    /// Loads front-end materials from Resources/NabzFX (Resources guarantees they and their shaders ship in the APK).
    public static class NabzRes
    {
        public static Material Gold, Text, Panel, Frame, Dot, Glint, Ring, Toon, Sky;
        public static Texture2D Logo;
        public static Font Font;
        static bool loaded;

        public static bool Load()
        {
            if (loaded && Gold && Text && Panel && Frame && Dot && Glint && Ring && Toon && Sky && Font) return true;   // re-load if a scene change unloaded them
            Gold = Resources.Load<Material>("NabzFX/M_Gold");
            Text = Resources.Load<Material>("NabzFX/M_Text");
            Panel = Resources.Load<Material>("NabzFX/M_Panel");
            Frame = Resources.Load<Material>("NabzFX/M_Frame");
            Dot = Resources.Load<Material>("NabzFX/M_Dot");
            Glint = Resources.Load<Material>("NabzFX/M_Glint");
            Ring = Resources.Load<Material>("NabzFX/M_Ring");
            Toon = Resources.Load<Material>("NabzFX/M_Toon");
            Sky = Resources.Load<Material>("NabzFX/M_Sky");
            Logo = Resources.Load<Texture2D>("NabzFX/NabzLogo");          // optional: your gold Logo C (transparent PNG)
            Font = Resources.Load<Font>("NabzFX/NabzFont");                // optional: a bold display font (.ttf/.otf)
            if (!Font) Font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            loaded = Gold && Text && Panel && Frame && Dot && Glint && Ring && Toon && Sky;
            if (!loaded) Debug.LogError("[NABZ] Front-end materials missing from Resources/NabzFX");
            return loaded;
        }

        public static Material Tinted(Material m, Color c)
        {
            var x = new Material(m);
            x.SetColor("_Color", c);
            return x;
        }

        /// Text material bound to the font atlas, kept in sync when the dynamic font rebuilds.
        public static Material FontMat(Material baseMat)
        {
            var m = new Material(baseMat);
            m.mainTexture = Font.material.mainTexture;
            Font.textureRebuilt += f => { if (m && f == Font) m.mainTexture = f.material.mainTexture; };
            return m;
        }

        public static TextMesh MakeText(Transform parent, string text, Vector3 localPos, float height, Color color, Material mat, TextAnchor anchor = TextAnchor.MiddleCenter)
        {
            var go = new GameObject("Text");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            var tm = go.AddComponent<TextMesh>();
            tm.font = Font; tm.fontSize = 96; tm.characterSize = height / 9.6f;
            tm.anchor = anchor;
            tm.alignment = anchor == TextAnchor.MiddleLeft || anchor == TextAnchor.UpperLeft ? TextAlignment.Left : TextAlignment.Center;
            tm.color = color; tm.richText = true;
            Font.RequestCharactersInTexture(System.Text.RegularExpressions.Regex.Replace(text ?? "", "<[^>]*>", ""), tm.fontSize);
            tm.text = text;
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;
            return tm;
        }

        public static GameObject Quad(Transform parent, string name, Vector3 localPos, Vector2 size, Material m)
        {
            var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Object.Destroy(q.GetComponent<Collider>());
            q.name = name;
            q.transform.SetParent(parent, false);
            q.transform.localPosition = localPos;
            q.transform.localScale = new Vector3(size.x, size.y, 1f);
            q.GetComponent<MeshRenderer>().sharedMaterial = m;
            return q;
        }
    }
}
