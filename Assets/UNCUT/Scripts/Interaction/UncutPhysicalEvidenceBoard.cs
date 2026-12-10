using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Uncut
{
    [DisallowMultipleComponent]
    public sealed class UncutPhysicalEvidenceBoard : MonoBehaviour
    {
        const int Columns = 4;
        static readonly Color PaperColor = new Color(.94f, .90f, .80f);
        static readonly Color Highlight = new Color(1f, .72f, .30f);

        readonly Dictionary<string, MeshRenderer> cards = new Dictionary<string, MeshRenderer>();
        readonly Dictionary<string, float> revealedAt = new Dictionary<string, float>();
        readonly HashSet<string> selection = new HashSet<string>();
        MaterialPropertyBlock colorBlock;
        string signature, activeCase;
        GameObject content;
        Material paper, thread, photo;

        public int CardCount => cards.Count;
        public int ConnectionCount { get; private set; }

        void Awake() => colorBlock = new MaterialPropertyBlock();

        public void Sync(CaseData data, IEnumerable<string> discovered, IEnumerable<string[]> established)
        {
            var ids = discovered.Where(data.evidence.ContainsKey).Distinct().ToArray();
            var pairs = established.Where(pair => pair.Length == 2 &&
                ids.Contains(pair[0]) && ids.Contains(pair[1])).ToArray();
            string next = data.id + ":" + string.Join(",", ids) + ":" +
                string.Join(";", pairs.Select(pair => string.Join(",", pair)));
            if (signature == next) return;

            bool sameCase = activeCase == data.id;
            var previous = sameCase ? new HashSet<string>(cards.Keys) : new HashSet<string>();
            signature = next;
            activeCase = data.id;
            selection.IntersectWith(ids);
            if (!sameCase) selection.Clear();
            if (content != null)
            {
                content.SetActive(false);
                Destroy(content);
            }
            cards.Clear();
            revealedAt.Clear();
            content = new GameObject("Discovered evidence");
            content.transform.SetParent(transform, false);

            if (paper == null)
            {
                var shader = Shader.Find("Universal Render Pipeline/Unlit");
                paper = new Material(shader) { color = PaperColor };
                thread = new Material(shader) { color = new Color(.76f, .17f, .13f) };
                photo = new Material(shader);
            }
            photo.mainTexture = Resources.Load<Texture2D>("UNCUT/" + data.poster);

            int rows = Mathf.Max(4, Mathf.CeilToInt(ids.Length / (float)Columns));
            float rowHeight = 1.48f / rows;
            var positions = new Dictionary<string, Vector3>();
            for (int i = 0; i < ids.Length; i++)
            {
                string id = ids[i];
                var pos = new Vector3(-.90f + (i % Columns) * .60f, .74f - (i / Columns + .5f) * rowHeight, -.15f);
                var pin = pos + new Vector3(0, rowHeight * .43f, -.028f);
                positions.Add(id, transform.TransformPoint(pin));
                AddCard(id, data.evidence[id].title, pos, pin, rowHeight);
                if (sameCase && !previous.Contains(id)) revealedAt.Add(id, Time.unscaledTime);
            }
            foreach (var pair in pairs)
                AddThread(positions[pair[0]], positions[pair[1]]);

            ConnectionCount = pairs.Length;
            ApplyColors();
        }

        void AddCard(string id, string title, Vector3 position, Vector3 pinPosition, float rowHeight)
        {
            var card = GameObject.CreatePrimitive(PrimitiveType.Cube);
            card.name = "Evidence " + id;
            card.layer = gameObject.layer;
            card.transform.SetParent(content.transform, false);
            card.transform.localPosition = position;
            card.transform.localScale = new Vector3(.54f, rowHeight * .90f, .015f);
            var renderer = card.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = paper;
            card.AddComponent<UncutEvidenceCardTarget>().EvidenceId = id;
            cards.Add(id, renderer);

            var pin = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            pin.name = "Pushpin";
            pin.transform.SetParent(content.transform, false);
            pin.transform.localPosition = pinPosition;
            pin.transform.localScale = Vector3.one * .029f;
            pin.GetComponent<Renderer>().sharedMaterial = thread;
            pin.GetComponent<Collider>().enabled = false;
            Destroy(pin.GetComponent<Collider>());

            var label = new GameObject("Evidence title");
            label.transform.SetParent(content.transform, false);
            label.transform.localPosition = position + new Vector3(-.24f, rowHeight * .34f, -.015f);
            var text = label.AddComponent<TextMesh>();
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.GetComponent<Renderer>().sharedMaterial = text.font.material;
            text.fontSize = 48;
            text.characterSize = Mathf.Min(.0095f, rowHeight * .026f);
            text.color = new Color(.08f, .10f, .12f);
            text.anchor = TextAnchor.UpperLeft;
            text.text = Wrap(title, id == "viral" ? 2 : 3);

            if (id == "viral" && photo.mainTexture != null)
            {
                var image = GameObject.CreatePrimitive(PrimitiveType.Quad);
                image.name = "Discovered video still";
                image.transform.SetParent(content.transform, false);
                image.transform.localPosition = position + new Vector3(0, -rowHeight * .22f, -.022f);
                image.transform.localScale = new Vector3(.42f, rowHeight * .33f, 1);
                image.GetComponent<Renderer>().sharedMaterial = photo;
                Destroy(image.GetComponent<Collider>());
            }
        }

        static string Wrap(string title, int maxLines)
        {
            const int lineLength = 21;
            var lines = new List<string>();
            string line = "";
            foreach (var word in title.Split(' '))
            {
                if (line.Length > 0 && line.Length + word.Length + 1 > lineLength)
                {
                    lines.Add(line);
                    if (lines.Count == maxLines)
                    {
                        lines[lines.Count - 1] = lines[lines.Count - 1].TrimEnd() + "…";
                        return string.Join("\n", lines);
                    }
                    line = "";
                }
                line += (line.Length > 0 ? " " : "") + (word.Length > lineLength ? word.Substring(0, lineLength - 1) + "…" : word);
            }
            lines.Add(line);
            return string.Join("\n", lines);
        }

        void AddThread(Vector3 a, Vector3 b)
        {
            var line = new GameObject("Established connection").AddComponent<LineRenderer>();
            line.transform.SetParent(content.transform, false);
            line.sharedMaterial = thread;
            line.startWidth = line.endWidth = .008f;
            line.positionCount = 3;
            line.SetPositions(new[] { a, (a + b) * .5f + new Vector3(0, -.022f, -.015f), b });
        }

        public void SetSelected(IEnumerable<string> ids)
        {
            selection.Clear();
            selection.UnionWith(ids);
            ApplyColors();
        }

        void Update()
        {
            if (revealedAt.Count == 0) return;
            ApplyColors();
            if (revealedAt.Values.All(start => Time.unscaledTime - start >= .8f)) revealedAt.Clear();
        }

        void ApplyColors()
        {
            foreach (var pair in cards)
            {
                float glow = revealedAt.TryGetValue(pair.Key, out float start) ?
                    1f - Mathf.Clamp01((Time.unscaledTime - start) / .8f) : 0f;
                colorBlock.SetColor("_BaseColor", selection.Contains(pair.Key)
                    ? Highlight : Color.Lerp(PaperColor, Highlight, glow));
                pair.Value.SetPropertyBlock(colorBlock);
            }
        }

        void OnDestroy()
        {
            if (paper != null) Destroy(paper);
            if (thread != null) Destroy(thread);
            if (photo != null) Destroy(photo);
        }
    }
}
