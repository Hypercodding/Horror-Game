using HollowLaws.Game.Office;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace HollowLaws.EditorTools.Story
{
    /// <summary>
    /// Tomorrow's Files in the office (research/31 §8, P3), added by OfficeBuilder: the 1960s rotary desk phone (greybox:
    /// a black Bakelite body, the dial and finger wheel, the handset in its cradle; the hero model is P6), the evening
    /// paper on the desk (its headline printed by DeskNewspaper at runtime), the bottom drawer's TOMORROW'S FILES label
    /// on the case cabinet (docs/tomorrow/refs/office_drawer.jpg), and the view looking down at the desk. Every piece is
    /// own work made from primitives here; no asset file beyond two materials.
    /// </summary>
    public static class OfficeStoryProps
    {
        private const string MatFolder = "Assets/Art/Materials";

        public static void Build(Transform root, OfficeCamera rig, GameObject cabinet)
        {
            Phone(root, new Vector3(0.52f, 0.792f, 2.36f), -18f);
            Paper(root, new Vector3(-0.48f, 0.792f, 2.4f), 9f);
            if (cabinet != null) DrawerLabel(root, cabinet);
            if (rig != null)
            {
                var t = new GameObject("View_Desk").transform;
                t.SetParent(root, false);
                var from = new Vector3(0.06f, 1.42f, 1.62f);
                t.SetPositionAndRotation(from, Quaternion.LookRotation(new Vector3(0.08f, 0.8f, 2.36f) - from));
                rig.desk = t;
            }
        }

        private static Material Mat(string name, Color color, float smooth)
        {
            string path = MatFolder + "/" + name + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, path); }
            m.SetColor("_BaseColor", color);
            m.SetFloat("_Smoothness", smooth);
            EditorUtility.SetDirty(m);
            return m;
        }

        private static GameObject Part(PrimitiveType type, string name, Transform parent, Vector3 pos, Vector3 euler, Vector3 scale, Material m)
        {
            var go = GameObject.CreatePrimitive(type);
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(euler);
            go.transform.localScale = scale;
            go.GetComponent<MeshRenderer>().sharedMaterial = m;
            return go;
        }

        /// <summary>A GPO-746-like rotary phone, ~22 x 24 x 13 cm, front facing the seated Warden (-Z).</summary>
        private static void Phone(Transform root, Vector3 at, float yaw)
        {
            var bakelite = Mat("M_Bakelite", new Color(0.025f, 0.025f, 0.027f), 0.78f);
            var chrome = Mat("M_DialChrome", new Color(0.62f, 0.6f, 0.56f), 0.7f);
            var phone = new GameObject("DeskPhone").transform;
            phone.SetParent(root, false);
            phone.SetPositionAndRotation(at, Quaternion.Euler(0f, yaw, 0f));
            // the body: a low block tapering to the top, the front sloped where the dial sits
            Part(PrimitiveType.Cube, "Base", phone, new Vector3(0, 0.025f, 0), Vector3.zero, new Vector3(0.22f, 0.05f, 0.24f), bakelite);
            Part(PrimitiveType.Cube, "Shoulders", phone, new Vector3(0, 0.07f, 0.025f), Vector3.zero, new Vector3(0.18f, 0.06f, 0.17f), bakelite);
            Part(PrimitiveType.Cube, "Slope", phone, new Vector3(0, 0.06f, -0.075f), new Vector3(-28f, 0, 0), new Vector3(0.19f, 0.03f, 0.11f), bakelite);
            // the dial: a chrome ring, the finger wheel and its centre card, on the slope
            var dial = new GameObject("Dial").transform;
            dial.SetParent(phone, false);
            dial.localPosition = new Vector3(0, 0.079f, -0.078f);
            dial.localRotation = Quaternion.Euler(-28f, 0, 0);
            Part(PrimitiveType.Cylinder, "Ring", dial, Vector3.zero, Vector3.zero, new Vector3(0.115f, 0.004f, 0.115f), chrome);
            Part(PrimitiveType.Cylinder, "Wheel", dial, new Vector3(0, 0.004f, 0), Vector3.zero, new Vector3(0.1f, 0.003f, 0.1f), bakelite);
            Part(PrimitiveType.Cylinder, "Card", dial, new Vector3(0, 0.006f, 0), Vector3.zero, new Vector3(0.04f, 0.002f, 0.04f), Mat("M_PhoneCard", new Color(0.85f, 0.82f, 0.74f), 0.2f));
            for (int i = 0; i < 10; i++)
            {
                float a = (i * 30f + 60f) * Mathf.Deg2Rad;
                Part(PrimitiveType.Cylinder, "Hole" + i, dial, new Vector3(Mathf.Cos(a) * 0.036f, 0.0055f, Mathf.Sin(a) * 0.036f), Vector3.zero, new Vector3(0.014f, 0.0015f, 0.014f), chrome);
            }
            // the cradle prongs and the handset lying across them (it rattles when the phone rings)
            Part(PrimitiveType.Cube, "ProngL", phone, new Vector3(-0.075f, 0.11f, 0.04f), Vector3.zero, new Vector3(0.025f, 0.03f, 0.05f), bakelite);
            Part(PrimitiveType.Cube, "ProngR", phone, new Vector3(0.075f, 0.11f, 0.04f), Vector3.zero, new Vector3(0.025f, 0.03f, 0.05f), bakelite);
            var handset = new GameObject("Handset").transform;
            handset.SetParent(phone, false);
            handset.localPosition = new Vector3(0, 0.135f, 0.04f);
            Part(PrimitiveType.Capsule, "Grip", handset, Vector3.zero, new Vector3(0, 0, 90f), new Vector3(0.035f, 0.1f, 0.035f), bakelite);
            Part(PrimitiveType.Cylinder, "Ear", handset, new Vector3(-0.095f, -0.012f, 0), Vector3.zero, new Vector3(0.055f, 0.018f, 0.055f), bakelite);
            Part(PrimitiveType.Cylinder, "Mouth", handset, new Vector3(0.095f, -0.012f, 0), Vector3.zero, new Vector3(0.055f, 0.018f, 0.055f), bakelite);
            // the curly cord, as a short dark coil to the side
            Part(PrimitiveType.Cylinder, "Cord", phone, new Vector3(-0.13f, 0.012f, 0.02f), new Vector3(0, 0, 90f), new Vector3(0.012f, 0.05f, 0.012f), bakelite);
            foreach (var r in phone.GetComponentsInChildren<MeshRenderer>()) r.lightProbeUsage = LightProbeUsage.BlendProbes;
            var hit = phone.gameObject.AddComponent<BoxCollider>();
            hit.center = new Vector3(0, 0.08f, 0);
            hit.size = new Vector3(0.3f, 0.2f, 0.3f);
            phone.gameObject.AddComponent<OfficeHotspot>().kind = OfficeHotspot.Kind.Phone;
            var p = phone.gameObject.AddComponent<DeskPhone>();
            p.handset = handset;
            var src = phone.gameObject.AddComponent<AudioSource>();
            HollowLaws.Game.Audio.MatronAudio.Spatial(src, 0.8f, 8f);
            src.playOnAwake = false;
            src.loop = true;
            src.volume = 0.6f;
            p.source = src;
        }

        /// <summary>The evening paper, folded once, lying on the desk; the headline is printed at runtime.</summary>
        private static void Paper(Transform root, Vector3 at, float yaw)
        {
            var newsprint = Mat("M_Newsprint", new Color(0.78f, 0.75f, 0.68f), 0.08f);
            var paper = new GameObject("EveningPaper").transform;
            paper.SetParent(root, false);
            paper.SetPositionAndRotation(at, Quaternion.Euler(0f, yaw, 0f));
            Part(PrimitiveType.Cube, "Sheet", paper, new Vector3(0, 0.002f, 0), Vector3.zero, new Vector3(0.3f, 0.004f, 0.4f), newsprint);
            var font = AssetDatabase.LoadAssetAtPath<Font>("Assets/Art/UI/Fonts/BarlowSemiCondensed-SemiBold.ttf") ?? Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            TextMesh Print(string name, string text, Vector3 pos, int size, float charSize, Color c)
            {
                var g = new GameObject(name);
                g.transform.SetParent(paper, false);
                g.transform.localPosition = pos;
                g.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);         // flat on the page, the top edge away from you
                var tm = g.AddComponent<TextMesh>();
                tm.font = font;
                tm.text = text;
                tm.fontSize = size;
                tm.characterSize = charSize;
                tm.anchor = TextAnchor.UpperCenter;
                tm.alignment = TextAlignment.Center;
                tm.color = c;
                g.GetComponent<MeshRenderer>().sharedMaterial = font.material;
                return tm;
            }
            var ink = new Color(0.08f, 0.07f, 0.06f);
            var mast = Print("Masthead", "THE EVENING POST", new Vector3(0, 0.0045f, 0.185f), 64, 0.0042f, ink);
            var head = Print("Headline", "", new Vector3(0, 0.0045f, 0.135f), 64, 0.0062f, ink);
            var hit = paper.gameObject.AddComponent<BoxCollider>();
            hit.center = new Vector3(0, 0.01f, 0);
            hit.size = new Vector3(0.32f, 0.03f, 0.42f);
            paper.gameObject.AddComponent<OfficeHotspot>().kind = OfficeHotspot.Kind.Newspaper;
            var d = paper.gameObject.AddComponent<DeskNewspaper>();
            d.headline = head;
            d.masthead = mast;
        }

        /// <summary>The bottom drawer's label holder: a card reading TOMORROW'S FILES in typewriter capitals.</summary>
        private static void DrawerLabel(Transform root, GameObject cabinet)
        {
            var b = OfficeBuilder.Bounds(cabinet);
            // the drawers face the room (-Z, seen from the desk; the capture of 2026-10-17 showed the -X side is the cabinet's
            // flank): the label on the bottom drawer, under the old holders
            var face = new Vector3(b.center.x, b.min.y + b.size.y * 0.13f, b.min.z - 0.004f);
            var card = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Object.DestroyImmediate(card.GetComponent<Collider>());
            card.name = "DrawerLabel_TomorrowsFiles";
            card.transform.SetParent(root, false);
            card.transform.SetPositionAndRotation(face, Quaternion.identity);
            card.transform.localScale = new Vector3(0.22f, 0.06f, 1f);
            card.GetComponent<MeshRenderer>().sharedMaterial = Mat("M_LabelCard", new Color(0.86f, 0.83f, 0.74f), 0.15f);
            var font = AssetDatabase.LoadAssetAtPath<Font>("Assets/Art/UI/Fonts/SpecialElite-Regular.ttf") ?? Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var g = new GameObject("Text");
            g.transform.SetParent(root, false);
            g.transform.SetPositionAndRotation(face + new Vector3(0f, 0f, -0.002f), Quaternion.identity);
            var tm = g.AddComponent<TextMesh>();
            tm.font = font;
            tm.text = "TOMORROW'S FILES";
            tm.fontSize = 48;
            tm.characterSize = 0.0036f;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.color = new Color(0.12f, 0.1f, 0.08f);
            g.GetComponent<MeshRenderer>().sharedMaterial = font.material;
        }
    }
}
