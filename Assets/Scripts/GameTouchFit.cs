using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// (2026-12-26 #TOUCH-EDGES1) Puts the finger buttons on the black bars beside the picture, not over it.
/// <para>A phone is wider than 16:9: the game shows its 16:9 picture in the middle and there is black at both sides. The buttons go
/// to the edge of the screen and get a little smaller, only as much as they need to fit there, so the picture stays free. The page
/// already leaves out the part of the screen where a phone has its camera and its round corners.</para>
/// <para>Buttons at the bottom of a side keep their drawing (one smaller group). Buttons at the top go in rows, from the edge.
/// With no bars, or bars too thin for a thumb, every button stays where the game drew it.</para>
/// <para>(2026-12-28 #TOUCH-UPRIGHT1) A phone held upright: the picture is a strip in the middle and there is black above and below.
/// The buttons go on the black below, the left ones at the left and the right ones at the right, as big as fits without touching
/// each other; the ones at the top stay at the top. Before, they kept the size of a phone lying down and were drawn over each other.</para>
/// <para>Shared file: the same, byte for byte, in every game that has it.</para>
/// </summary>
public sealed class GameTouchFit
{
    private const float Edge = 16f;           // units (1080 = the height of the screen) from the edge of the screen
    private const float Gap = 14f;            // between the buttons and the picture
    private const float ThinnestBar = 160f;   // a bar under this has no room for a thumb
    private const float Smallest = 0.75f;     // of its drawn size
    private const float Picture = 9f / 16f;   // upright: the height of the picture, as a part of the width of the screen
    private const float UprightLow = 0.4f;    // upright: where the spare room of the black below goes; 0 = all of it over the buttons

    private sealed class Item
    {
        public RectTransform rect;
        public Vector2 position, anchor, size;
        public Vector3 scale;
        public bool chosen;                   // its place on a bar was chosen by hand
        public Vector2 chosenPosition;
        public float chosenScale;
        public float outer;                   // from the edge of the screen to its near side
        public bool lowered;                  // upright, a top button that goes with the ones at the bottom
        public Vector2 loweredPosition;
    }

    private readonly List<Item> items = new List<Item>();
    private readonly List<Item> group = new List<Item>();
    private RectTransform root;

    /// <summary>The height of the screen, in units, that the buttons were drawn for (a phone lying down).</summary>
    public float DrawnFor = 1080f;
    /// <summary>Upright the picture fills the whole screen: the buttons keep their height from the bottom.</summary>
    public bool FillsUpright;
    /// <summary>Upright, never bigger than this many times their drawn size.</summary>
    public float MostUpright = 10f;

    private float lastBar = -1f;
    private Vector2 lastSize;

    /// <summary>Forgets every button (they were built again).</summary>
    public void Clear()
    {
        items.Clear();
        root = null;
        lastBar = -1f;
    }

    public void Add(RectTransform rect)
    {
        if (rect != null)
            Add(rect, rect.sizeDelta);
    }

    /// <summary>A button, or a group of them with one parent: the size is what the whole group takes.</summary>
    public void Add(RectTransform rect, Vector2 size)
    {
        if (rect == null)
            return;
        items.Add(new Item { rect = rect, position = rect.anchoredPosition, anchor = rect.anchorMin, scale = rect.localScale, size = size });
        lastBar = -1f;
    }

    /// <summary>A button with its own place on a bar, for a game with more buttons than a bar can hold as they are drawn.</summary>
    public void Add(RectTransform rect, Vector2 positionOnBar, float scaleOnBar)
    {
        if (rect == null)
            return;
        Add(rect);
        Item item = items[items.Count - 1];
        item.chosen = true;
        item.chosenPosition = positionOnBar;
        item.chosenScale = scaleOnBar;
    }

    /// <summary>Upright, a button of the top goes down with the others, near the thumb: its place from the bottom corner of its side.</summary>
    public void Lower(RectTransform rect, Vector2 positionFromBottom)
    {
        for (int i = 0; i < items.Count; i++)
        {
            if (items[i].rect != rect)
                continue;
            items[i].lowered = true;
            items[i].loweredPosition = positionFromBottom;
        }
    }

    /// <summary>Once a frame. bar = the width of the black at one side, as a part of the width of the screen (0 = none).</summary>
    public void Keep(float bar)
    {
        if (items.Count == 0 || items[0].rect == null)
            return;
        if (root == null)
        {
            Canvas canvas = items[0].rect.GetComponentInParent<Canvas>();
            if (canvas == null)
                return;
            root = (RectTransform)canvas.rootCanvas.transform;
        }
        Vector2 size = root.rect.size;
        if (Mathf.Approximately(bar, lastBar) && size == lastSize)
            return;
        lastBar = bar;
        lastSize = size;

        for (int i = 0; i < items.Count; i++)
        {
            Item item = items[i];
            if (item.rect == null)
                continue;
            if (item.lowered)
                item.rect.anchorMin = item.rect.anchorMax = item.anchor;
            item.rect.anchoredPosition = item.position;
            item.rect.localScale = item.scale;
        }
        if (size.y > size.x)
        {
            Upright(size);
            return;
        }
        float room = bar * size.x;
        if (room < ThinnestBar)
            return;
        room -= Gap;
        for (int side = 0; side < 2; side++)
        {
            Bottom(side == 1, room);
            Top(side == 1, room);
        }
    }

    // -------------------- UPRIGHT --------------------

    private void Upright(Vector2 size)
    {
        // As big as on the same phone lying down, where the short side of the screen is the height the buttons were drawn for.
        float scale = size.x / DrawnFor;
        float unit = scale / Picture, edge = Edge * unit;   // a canvas that follows the width has more units on the same screen
        float below = (size.y - size.x * Picture) * 0.5f - Gap * unit;
        Rect left = Bounds(false), right = Bounds(true);
        float wide = left.width + right.width, tall = Mathf.Max(left.height, right.height);
        scale = Mathf.Min(scale, MostUpright);
        if (wide > 0f)
            scale = Mathf.Min(scale, (size.x - edge * 2f - Gap * 2f * unit) / wide);
        if (tall > 0f && !FillsUpright)
            scale = Mathf.Min(scale, (below - edge) / tall);
        for (int i = 0; i < items.Count; i++)
        {
            Item item = items[i];
            if (item.rect == null)
                continue;
            if (Mathf.Approximately(item.anchor.x, 0.5f))
            {
                item.rect.localScale = item.scale * scale;
                item.rect.anchoredPosition = item.position * scale;
                continue;
            }
            bool onRight = item.anchor.x > 0.5f;
            if (!AtBottom(item))
            {
                Put(item, onRight, Outer(item.rect, item.position, item.size, onRight) * scale, item.position.y * scale, scale);
                continue;
            }
            Rect box = onRight ? right : left, place = Place(item, onRight);
            float low = FillsUpright ? box.y
                : edge + Mathf.Max(0f, below - edge - tall * scale) * UprightLow + (tall - box.height) * scale * 0.5f;
            if (item.lowered)
                item.rect.anchorMin = item.rect.anchorMax = new Vector2(item.anchor.x, 0f);
            Put(item, onRight, edge + (place.x - box.x) * scale, low + (place.y - box.y + item.rect.pivot.y * place.height) * scale,
                scale * (item.chosen ? item.chosenScale : 1f));
        }
    }

    private static bool AtBottom(Item item)
    {
        return item.lowered || item.anchor.y <= 0.5f;
    }

    /// <summary>What a button at the bottom takes: x from its edge of the screen, y from the bottom.</summary>
    private static Rect Place(Item item, bool right)
    {
        Vector2 size = item.chosen ? item.size * item.chosenScale : item.size;
        Vector2 position = item.lowered ? item.loweredPosition : item.chosen ? item.chosenPosition : item.position;
        return new Rect(Outer(item.rect, position, size, right), position.y - item.rect.pivot.y * size.y, size.x, size.y);
    }

    /// <summary>What the buttons at the bottom of a side take together.</summary>
    private Rect Bounds(bool right)
    {
        bool any = false;
        var all = new Rect(0f, 0f, 0f, 0f);
        for (int i = 0; i < items.Count; i++)
        {
            Item item = items[i];
            if (item.rect == null || Mathf.Approximately(item.anchor.x, 0.5f) || item.anchor.x > 0.5f != right || !AtBottom(item))
                continue;
            Rect place = Place(item, right);
            all = any ? Rect.MinMaxRect(Mathf.Min(all.xMin, place.xMin), Mathf.Min(all.yMin, place.yMin),
                Mathf.Max(all.xMax, place.xMax), Mathf.Max(all.yMax, place.yMax)) : place;
            any = true;
        }
        return all;
    }

    private static float Outer(RectTransform rect, Vector2 position, Vector2 size, bool right)
    {
        return right ? -(position.x + (1f - rect.pivot.x) * size.x) : position.x - rect.pivot.x * size.x;
    }

    // -------------------- LYING DOWN --------------------

    private void Collect(bool right, bool top)
    {
        group.Clear();
        for (int i = 0; i < items.Count; i++)
        {
            Item item = items[i];
            if (item.rect == null || Mathf.Approximately(item.anchor.x, 0.5f) || item.anchor.x > 0.5f != right || item.anchor.y > 0.5f != top)
                continue;
            if (item.chosen)
            {
                item.rect.anchoredPosition = item.chosenPosition;
                item.rect.localScale = item.scale * item.chosenScale;
                continue;
            }
            item.outer = Outer(item.rect, item.position, item.size, right);
            group.Add(item);
        }
    }

    private void Bottom(bool right, float room)
    {
        Collect(right, false);
        if (group.Count == 0)
            return;
        float outer = float.MaxValue, inner = 0f, low = float.MaxValue;
        for (int i = 0; i < group.Count; i++)
        {
            Item item = group[i];
            outer = Mathf.Min(outer, item.outer);
            inner = Mathf.Max(inner, item.outer + item.size.x);
            low = Mathf.Min(low, item.position.y - item.rect.pivot.y * item.size.y);
        }
        float edge = Mathf.Min(outer, Edge);
        float scale = Mathf.Clamp((room - edge) / Mathf.Max(1f, inner - outer), Smallest, 1f);
        for (int i = 0; i < group.Count; i++)
        {
            Item item = group[i];
            float y = item.position.y - item.rect.pivot.y * item.size.y;
            Put(item, right, edge + (item.outer - outer) * scale, low + (y - low) * scale + item.rect.pivot.y * item.size.y * scale, scale);
        }
    }

    private void Top(bool right, float room)
    {
        Collect(right, true);
        if (group.Count == 0)
            return;
        group.Sort((a, b) => a.outer.CompareTo(b.outer));
        float edge = Mathf.Min(group[0].outer, Edge), x = edge, down = 0f, tallest = 0f;
        for (int i = 0; i < group.Count; i++)
        {
            Item item = group[i];
            if (x > edge && x + item.size.x > room)
            {
                x = edge;
                down += tallest + Edge;
                tallest = 0f;
            }
            Put(item, right, x, item.position.y - down, 1f);
            x += item.size.x + Edge;
            tallest = Mathf.Max(tallest, item.size.y);
        }
    }

    private static void Put(Item item, bool right, float outer, float y, float scale)
    {
        float pivot = item.rect.pivot.x, width = item.size.x * scale;
        item.rect.localScale = item.scale * scale;
        item.rect.anchoredPosition = new Vector2(right ? -(outer + (1f - pivot) * width) : outer + pivot * width, y);
    }
}
