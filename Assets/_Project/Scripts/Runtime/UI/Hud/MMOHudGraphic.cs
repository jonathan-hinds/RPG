using UnityEngine;
using UnityEngine.UI;

namespace RPGClone.UI
{
    // All dimensions are canvas units. Mesh edges stay the same width as their panels grow.
    [RequireComponent(typeof(CanvasRenderer))]
    internal sealed class MMOHudGraphic : MaskableGraphic
    {
        internal enum Shape
        {
            Tray, Window, Socket, Outline, Experience, Compass, Plaque, Button,
            Shield, Book, Scroll, Friends, Exit, Pack, Close, Plus, Minus, Map,
            Panel, Sheet, Card, SelectedCard, Action, Coins, Blade, Hammer, Crest, Letter, Unlearn,
            Tombstone, CorpseArrow
        }

        [SerializeField] private Shape shape;
        private VertexHelper mesh;
        private static readonly Color32 Ink = new(7, 10, 16, 250);
        private static readonly Color32 Brass = new(177, 133, 74, 255);
        private static readonly Color32 Light = new(254, 220, 152, 255);
        private static readonly Color32 Steel = new(71, 81, 95, 255);
        private static readonly Color32 Slate = new(32, 41, 55, 250);
        private static readonly Color32 Sea = new(80, 215, 204, 255);

        protected override void Awake()
        {
            base.Awake();
            useLegacyMeshGeneration = false;
        }

        internal void SetShape(Shape value)
        {
            shape = value;
            raycastTarget = false;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            mesh = vh;
            mesh.Clear();
            Rect r = rectTransform.rect;
            if (r.width < 2 || r.height < 2) return;
            float x = r.center.x, y = r.center.y;
            switch (shape)
            {
                case Shape.Socket:
                    Plate(r, 5, Ink, Ink);
                    Plate(Inset(r, 1), 4, Steel, new Color32(125, 110, 87, 255));
                    Plate(Inset(r, 2), 3, new Color32(31, 40, 54, 255), new Color32(13, 17, 25, 255));
                    Diamond(r.center, 4, new Color32(79, 91, 108, 80));
                    Diamond(r.center, 2, Slate);
                    break;
                case Shape.Outline:
                    Rim(r, 5, 2, color);
                    break;
                case Shape.Button:
                    Plate(r, 5, Ink, Ink);
                    Plate(Inset(r, 1), 4, new Color32(98, 78, 57, 255), Brass);
                    Plate(Inset(r, 2), 3, new Color32(16, 20, 28, 255), new Color32(52, 60, 70, 255));
                    break;
                case Shape.Card:
                case Shape.SelectedCard:
                case Shape.Action:
                    bool accent = shape != Shape.Card;
                    Plate(r, 5, Ink, Ink);
                    Plate(Inset(r, 1), 4, accent ? Brass : Steel, accent ? Light : Steel);
                    Plate(Inset(r, 2), 3, accent ? new Color32(16, 47, 54, 255) : new Color32(20, 26, 37, 255),
                        accent ? new Color32(39, 91, 94, 255) : new Color32(43, 54, 70, 255));
                    if (shape == Shape.SelectedCard)
                        Line(new(r.xMin+3, r.yMin+5), new(r.xMin+3, r.yMax-5), 2, Sea);
                    break;
                case Shape.Experience:
                    for (int i = 1; i < 20; i++)
                    {
                        float tick = r.xMin + i * r.width / 20;
                        Line(new(tick, r.yMin), new(tick, r.yMax), 1, new Color(0, 0, 0, .6f));
                    }
                    Rim(r, 0, 1, Brass);
                    break;
                case Shape.Compass:
                    Compass(r.center, r.width / 2);
                    break;
                case Shape.Tray:
                case Shape.Plaque:
                case Shape.Panel:
                case Shape.Sheet:
                case Shape.Window:
                    Plate(r, 9, Ink, Ink);
                    Plate(Inset(r, 2), 8, new Color32(104, 76, 45, 255), new Color32(225, 183, 114, 255));
                    Plate(Inset(r, 3.5f), 7, Ink, Slate);
                    Rim(Inset(r, 5), 6, 1, new Color32(86, 90, 97, 130));
                    if (shape == Shape.Panel) break;
                    if (shape == Shape.Sheet)
                    {
                        float rule = r.yMax - 54;
                        Line(new(r.xMin+12,rule), new(r.xMax-12,rule), 1, Brass);
                        Diamond(new(x,rule), 6, Ink);
                        Diamond(new(x,rule), 4, Brass);
                        Diamond(new(x,rule), 2, Sea);
                    }
                    else if (shape == Shape.Window)
                    {
                        Line(new(r.xMin + 10, r.yMax - 42), new(r.xMax - 10, r.yMax - 42), 1, Brass);
                        Line(new(r.xMin + 10, r.yMin + 36), new(r.xMax - 10, r.yMin + 36), 1, Steel);
                    }
                    else
                    {
                        foreach (int side in new[] { -1, 1 })
                        {
                            Vector2 p = new(x + side * (r.width / 2 - 3), y);
                            float d = shape == Shape.Plaque ? 5 : 9;
                            Diamond(p, d + 2, Ink);
                            Diamond(p, d, Brass);
                            Diamond(p, d - 2, Ink);
                            Diamond(p, d - 3, Sea);
                            Diamond(p + Vector2.up, (d - 3) * .45f, Color.white);
                        }
                    }
                    break;
                default:
                    Glyph(r.center, Mathf.Min(r.width, r.height) / 24);
                    break;
            }
            mesh = null;
        }

        private void Compass(Vector2 p, float radius)
        {
            Ring(p, radius, 9, Ink);
            Ring(p, radius - 1, 1.5f, Brass);
            Ring(p, radius - 3, 4, Slate);
            Ring(p, radius - 7, 1, Light);
            for (int i = 0; i < 60; i++)
            {
                Vector2 dir = Direction(i / 60f);
                bool major = i % 5 == 0;
                Line(p + dir * (radius - 3), p + dir * (radius - (major ? 9 : 5)), major ? 2 : 1, major ? Light : Brass);
                if (i % 15 == 0)
                {
                    Vector2 point = p + dir * (radius - 4);
                    Diamond(point, 7, Ink);
                    Diamond(point, 5, Light);
                    Diamond(point, 3, i == 0 ? Sea : Brass);
                }
            }
        }

        private void Glyph(Vector2 p, float s)
        {
            Vector2 At(float x, float y) => p + new Vector2(x, y) * s;
            void Path(params Vector2[] points)
            {
                for (int i = 1; i < points.Length; i++)
                    Line(points[i - 1], points[i], 1.85f * s, color);
            }
            switch (shape)
            {
                case Shape.CorpseArrow:
                    // The point faces north at zero rotation. A dark rim keeps the
                    // red split fletching legible over both grass and rock.
                    void Arrow(float tip, float wing, float tail, float notch, Color left, Color right)
                    {
                        Quad(At(0,notch), At(-wing,tail), At(0,tip), At(0,notch), left, left);
                        Quad(At(0,notch), At(0,tip), At(wing,tail), At(0,notch), right, right);
                    }
                    Arrow(12, 11, -11, -6, Ink, Ink);
                    Arrow(9, 8, -8, -4, Light, Brass);
                    Arrow(6.8f, 6.3f, -6.2f, -2.8f, new Color32(255,60,38,255), new Color32(187,15,19,255));
                    break;
                case Shape.Tombstone:
                    var slab = new Rect(At(-8.5f,-9), new Vector2(17,20)*s);
                    Plate(slab, 5*s, Ink, Ink);
                    Plate(Inset(slab, 1.7f*s), 4*s, new Color32(122,137,160,255), Color.white);
                    Diamond(At(0,3), 4.5f*s, Slate);
                    Diamond(At(0,3), 2.6f*s, new Color32(65,233,255,255));
                    Line(At(-3,-3), At(3,-3), 1.5f*s, Slate);
                    Line(At(-9,-8), At(9,-8), 5*s, Ink);
                    Line(At(-8,-8), At(8,-8), 2*s, Light);
                    break;
                case Shape.Unlearn:
                    Ring(p, 11 * s, 3 * s, color);
                    Line(At(-7,-7), At(7,7), 3 * s, color);
                    break;
                case Shape.Letter:
                    var parchment = new Rect(At(-11,-7.5f), new Vector2(22,15)*s);
                    Plate(parchment, 1.6f*s, Ink, Ink);
                    Plate(Inset(parchment, 1.1f*s), s, new Color32(209,137,55,255), new Color32(255,244,190,255));
                    foreach (int side in new[]{-1,1})
                    {
                        Line(At(side*9,-6), At(0,1), .9f*s, Brass);
                        Line(At(side*10,6), At(0,-1), 1.6f*s, new Color32(109,49,28,255));
                    }
                    Diamond(At(0,-1), 4*s, new Color32(113,23,19,255));
                    Diamond(At(0,-.6f), 3*s, new Color32(237,56,25,255));
                    Diamond(At(0,0), 1.1f*s, Light);
                    break;
                case Shape.Coins:
                    Ring(At(-3,-2), 7*s, 2*s, color);
                    Diamond(At(-3,-2), 2.5f*s, color);
                    Path(At(-3,7), At(1,10), At(6,9), At(10,5), At(10,0), At(7,-4));
                    break;
                case Shape.Blade:
                    Path(At(-5,-2), At(5,8), At(10,10), At(8,5), At(-2,-5));
                    Path(At(-9,1), At(1,-9));
                    Path(At(-4,-4), At(-9,-9));
                    Diamond(At(-9,-9), 2*s, color);
                    break;
                case Shape.Hammer:
                    Path(At(-4,6), At(0,10), At(10,0), At(6,-4), At(-4,6));
                    Path(At(0,1), At(-10,-8), At(-8,-10), At(1,0));
                    break;
                case Shape.Crest:
                    foreach (int sign in new[] { -1, 1 })
                    {
                        Vector2 Side(float x, float y) => At(sign*x, y);
                        for (int i = 0; i < 3; ++i)
                        {
                            float h = 5 - i * 2.7f;
                            float span = 11 - i * 1.5f;
                            Quad(Side(5,h-2), Side(5,h), Side(span,h+2), Side(span-1,h), Brass, Light);
                        }
                        Quad(p, At(0,8), Side(6,5.5f), Side(5,-3), Brass, Light);
                        Quad(p, Side(5,-3), Side(3,-6), At(0,-8), Light, Brass);
                        Quad(p, At(0,7), Side(5,5), Side(4,-3), Ink, Steel);
                        Quad(p, Side(4,-3), Side(2,-5), At(0,-6.5f), Ink, Slate);
                    }
                    Diamond(p, 3.6f*s, Brass);
                    Diamond(p, 3.2f*s, Ink);
                    Diamond(p, 2.6f*s, Sea);
                    Diamond(At(0,.7f), 1.1f*s, Color.white);
                    break;
                case Shape.Shield:
                    Path(At(0,10), At(9,7), At(8,-2), At(5,-7), At(0,-10), At(-5,-7), At(-8,-2), At(-9,7), At(0,10));
                    Diamond(p, 4*s, color);
                    break;
                case Shape.Book:
                    Path(At(0,-8), At(-5,-6), At(-10,-6), At(-10,8), At(-5,8), At(0,6),
                        At(5,8), At(10,8), At(10,-6), At(5,-6), At(0,-8), At(0,6));
                    Path(At(5,8), At(5,1));
                    break;
                case Shape.Scroll:
                    Path(At(-7,5), At(-10,5), At(-10,8), At(-8,9), At(7,9), At(9,7), At(9,-5));
                    Path(At(-6,8), At(-6,-7), At(-4,-9), At(7,-9), At(9,-7), At(9,-5), At(-1,-5), At(-1,-8));
                    Path(At(-2,4), At(5,4));
                    Path(At(-2,0), At(3,0));
                    break;
                case Shape.Friends:
                    Ring(At(-3,4), 4.7f*s, 1.9f*s, color);
                    Ring(At(6,4), 3.3f*s, 1.8f*s, color);
                    Path(At(-10,-8), At(-9,-4), At(-5,-2), At(-1,-2), At(3,-4), At(4,-8));
                    Path(At(5,-2), At(8,-2), At(10,-5), At(10,-7));
                    break;
                case Shape.Exit:
                    Path(At(3,5), At(3,9), At(-8,9), At(-8,-9), At(3,-9), At(3,-5));
                    Path(At(-3,0), At(10,0));
                    Path(At(6,4), At(10,0), At(6,-4));
                    break;
                case Shape.Pack:
                    Path(At(-4,6), At(-3,10), At(3,10), At(4,6));
                    Path(At(-8,6), At(8,6), At(9,-7), At(7,-9), At(-7,-9), At(-9,-7), At(-8,6));
                    Path(At(-8,2), At(-4,-1), At(4,-1), At(8,2));
                    Diamond(At(0,-2), 2.7f*s, color);
                    break;
                case Shape.Close:
                    Path(At(-7,-7), At(7,7));
                    Path(At(-7,7), At(7,-7));
                    break;
                case Shape.Plus:
                case Shape.Minus:
                    Path(At(-8,0), At(8,0));
                    if (shape == Shape.Plus) Path(At(0,8), At(0,-8));
                    break;
                case Shape.Map:
                    Path(At(-10,6), At(-3,9), At(3,6), At(10,9), At(10,-6), At(3,-9),
                        At(-3,-6), At(-10,-9), At(-10,6));
                    Path(At(-3,9), At(-3,-6));
                    Path(At(3,6), At(3,-9));
                    break;
            }
        }

        private static Rect Inset(Rect r, float d) => Rect.MinMaxRect(r.xMin+d, r.yMin+d, r.xMax-d, r.yMax-d);

        private void Plate(Rect r, float cut, Color bottom, Color top)
        {
            Color Shade(float y) => Color.Lerp(bottom, top, (y - r.yMin) / r.height);
            float l = r.xMin, b = r.yMin, t = r.yMax, h = r.xMax;
            Quad(new(l+cut,b), new(l,b+cut), new(h,b+cut), new(h-cut,b), bottom, Shade(b+cut));
            Quad(new(l,b+cut), new(l,t-cut), new(h,t-cut), new(h,b+cut), Shade(b+cut), Shade(t-cut));
            Quad(new(l,t-cut), new(l+cut,t), new(h-cut,t), new(h,t-cut), Shade(t-cut), top);
        }

        private void Rim(Rect r, float cut, float width, Color c)
        {
            Vector2 Corner(Rect box, float d, int i) => i switch
            {
                0 => new(box.xMin+d, box.yMin), 1 => new(box.xMin, box.yMin+d),
                2 => new(box.xMin, box.yMax-d), 3 => new(box.xMin+d, box.yMax),
                4 => new(box.xMax-d, box.yMax), 5 => new(box.xMax, box.yMax-d),
                6 => new(box.xMax, box.yMin+d), _ => new(box.xMax-d, box.yMin)
            };
            Rect inner = Inset(r, width);
            float bevel = Mathf.Max(0, cut-width*.5f);
            for (int i = 0; i < 8; i++)
            {
                int j = (i + 1) % 8;
                Quad(Corner(r,cut,i), Corner(r,cut,j), Corner(inner,bevel,j), Corner(inner,bevel,i), c,c);
            }
        }

        private static Vector2 Direction(float turn)
        {
            float a = turn * 2 * Mathf.PI;
            return new Vector2(Mathf.Sin(a), Mathf.Cos(a));
        }

        private void Ring(Vector2 p, float radius, float width, Color c)
        {
            int steps = radius > 20 ? 128 : 20;
            Vector2 a = Vector2.up;
            for (int i = 1; i <= steps; i++)
            {
                Vector2 b = Direction((float)i / steps);
                Quad(p+a*radius, p+b*radius, p+b*(radius-width), p+a*(radius-width), c,c);
                a = b;
            }
        }

        private void Line(Vector2 a, Vector2 b, float width, Color c)
        {
            Vector2 d = (b-a).normalized * (width*.5f);
            Vector2 n = new(-d.y, d.x);
            Quad(a-d-n, a-d+n, b+d+n, b+d-n, c,c);
        }

        private void Diamond(Vector2 p, float size, Color c)
        {
            Quad(p+Vector2.down*size, p+Vector2.left*size, p+Vector2.up*size, p+Vector2.right*size, c,c);
        }

        private void Quad(Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color low, Color high)
        {
            int i = mesh.currentVertCount;
            mesh.AddVert(a, low, Vector2.zero);
            mesh.AddVert(b, high, Vector2.zero);
            mesh.AddVert(c, high, Vector2.zero);
            mesh.AddVert(d, low, Vector2.zero);
            mesh.AddTriangle(i, i+1, i+2);
            mesh.AddTriangle(i, i+2, i+3);
        }
    }
}
