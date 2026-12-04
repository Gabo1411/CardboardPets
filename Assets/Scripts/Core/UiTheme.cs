using UnityEngine;

namespace CardboardPets.Core
{
    /// <summary>
    /// Aspecto común de la interfaz (IMGUI): paneles de madera oscura con borde de cartón,
    /// botones kraft, sliders y etiquetas crema. Se aplica con UiTheme.Begin() al inicio de OnGUI.
    /// </summary>
    public static class UiTheme
    {
        public static readonly Color Cream = new Color(0.96f, 0.91f, 0.80f);
        public static readonly Color Kraft = new Color(0.74f, 0.55f, 0.34f);
        public static readonly Color Orange = new Color(0.95f, 0.58f, 0.18f);
        public static readonly Color Ink = new Color(0.20f, 0.12f, 0.07f);

        static GUISkin skin;
        static GUIStyle title, swatch, heading, hint, centered, tag, slot, slotHot;
        static Font font, fontBold;

        /// <summary>Aplica el tema. Llamar al comienzo de OnGUI.</summary>
        public static void Begin()
        {
            if (skin == null) Build();
            GUI.skin = skin;
        }

        /// <summary>Estilo para recuadros de color (la tinta se aplica con GUI.backgroundColor).</summary>
        public static GUIStyle Swatch { get { if (skin == null) Build(); return swatch; } }
        public static GUIStyle Title { get { if (skin == null) Build(); return title; } }
        public static GUIStyle Heading { get { if (skin == null) Build(); return heading; } }
        public static GUIStyle Hint { get { if (skin == null) Build(); return hint; } }
        public static GUIStyle Centered { get { if (skin == null) Build(); return centered; } }
        /// <summary>Etiqueta flotante con el nombre de una criatura (fondo oscuro, borde de cartón).</summary>
        public static GUIStyle Tag { get { if (skin == null) Build(); return tag; } }
        /// <summary>Casilla de la bandeja de accesorios (miniatura sobre fondo oscuro) y su versión resaltada.</summary>
        public static GUIStyle Slot { get { if (skin == null) Build(); return slot; } }
        public static GUIStyle SlotHot { get { if (skin == null) Build(); return slotHot; } }

        /// <summary>Panel con título, dibujado con el estilo del tema.</summary>
        public static void Panel(Rect r, string text)
        {
            Begin();
            GUI.Box(r, text);
        }

        // ------------------------------------------------------------------ Construcción

        static void Build()
        {
            font = Font.CreateDynamicFontFromOSFont(new[] { "Segoe UI", "Calibri", "Arial" }, 14);
            fontBold = Font.CreateDynamicFontFromOSFont(new[] { "Georgia", "Cambria", "Times New Roman" }, 16);

            skin = ScriptableObject.CreateInstance<GUISkin>();
            skin.hideFlags = HideFlags.HideAndDontSave;
            skin.font = font;

            var panelTex = Rounded(48, 14, new Color(0.13f, 0.095f, 0.07f, 0.93f), new Color(0.74f, 0.55f, 0.34f, 1f), 2);
            var btn = Rounded(32, 9, new Color(0.74f, 0.55f, 0.34f), new Color(0.46f, 0.31f, 0.18f), 2);
            var btnHover = Rounded(32, 9, new Color(0.84f, 0.65f, 0.42f), new Color(0.46f, 0.31f, 0.18f), 2);
            var btnActive = Rounded(32, 9, new Color(0.58f, 0.42f, 0.26f), new Color(0.35f, 0.23f, 0.13f), 2);
            var btnOn = Rounded(32, 9, new Color(0.95f, 0.62f, 0.22f), new Color(0.55f, 0.30f, 0.10f), 2);
            var btnOff = Rounded(32, 9, new Color(0.45f, 0.36f, 0.28f), new Color(0.30f, 0.22f, 0.15f), 2);
            var white = Rounded(32, 9, Color.white, new Color(0.25f, 0.18f, 0.12f), 2);

            // --- Panel
            var box = new GUIStyle(skin.box)
            {
                alignment = TextAnchor.UpperCenter,
                font = fontBold, fontSize = 16, fontStyle = FontStyle.Bold,
                padding = new RectOffset(10, 10, 8, 10),
                border = new RectOffset(14, 14, 14, 14),
            };
            SetAll(box, panelTex, Cream);
            skin.box = box;

            // --- Etiqueta
            var label = new GUIStyle(skin.label) { wordWrap = true, fontSize = 13, richText = true };
            label.normal.textColor = Cream;
            skin.label = label;

            // --- Botón
            var button = new GUIStyle(skin.button)
            {
                alignment = TextAnchor.MiddleCenter, fontSize = 13, fontStyle = FontStyle.Bold,
                border = new RectOffset(9, 9, 9, 9),
                padding = new RectOffset(8, 8, 5, 6),
                margin = new RectOffset(3, 3, 3, 3),
                wordWrap = true,
            };
            button.normal.background = btn; button.hover.background = btnHover;
            button.active.background = btnActive; button.focused.background = btn;
            button.onNormal.background = btnOn; button.onHover.background = btnOn;
            button.onActive.background = btnActive; button.onFocused.background = btnOn;
            foreach (var st in new[] { button.normal, button.hover, button.active, button.focused,
                                       button.onNormal, button.onHover, button.onActive, button.onFocused })
                st.textColor = Ink;
            skin.button = button;

            // --- Toggle (casilla)
            var toggle = new GUIStyle(skin.toggle) { fontSize = 13, wordWrap = true, padding = new RectOffset(24, 0, 2, 2) };
            toggle.normal.background = Rounded(20, 6, new Color(0.25f, 0.19f, 0.14f), Kraft, 2);
            toggle.hover.background = Rounded(20, 6, new Color(0.34f, 0.26f, 0.18f), Kraft, 2);
            toggle.active.background = toggle.hover.background;
            toggle.onNormal.background = Rounded(20, 6, Orange, Kraft, 2);
            toggle.onHover.background = Rounded(20, 6, new Color(1f, 0.70f, 0.30f), Kraft, 2);
            toggle.onActive.background = toggle.onHover.background;
            toggle.border = new RectOffset(6, 6, 6, 6);
            foreach (var st in new[] { toggle.normal, toggle.hover, toggle.active, toggle.onNormal, toggle.onHover, toggle.onActive })
                st.textColor = Cream;
            skin.toggle = toggle;

            // --- Sliders
            var track = Rounded(16, 6, new Color(0.07f, 0.05f, 0.04f), new Color(0.46f, 0.31f, 0.18f), 1);
            var thumb = Rounded(24, 11, Orange, new Color(0.55f, 0.30f, 0.10f), 2);
            var thumbH = Rounded(24, 11, new Color(1f, 0.72f, 0.34f), new Color(0.55f, 0.30f, 0.10f), 2);
            var hs = new GUIStyle(skin.horizontalSlider)
            {
                fixedHeight = 10, border = new RectOffset(5, 5, 5, 5),
                margin = new RectOffset(4, 4, 8, 8),
            };
            hs.normal.background = track;
            skin.horizontalSlider = hs;
            var ht = new GUIStyle(skin.horizontalSliderThumb) { fixedWidth = 16, fixedHeight = 16, border = new RectOffset(7, 7, 7, 7) };
            ht.normal.background = thumb; ht.hover.background = thumbH; ht.active.background = thumbH;
            skin.horizontalSliderThumb = ht;

            // --- Scroll
            var vs = new GUIStyle(skin.verticalScrollbar) { fixedWidth = 8, border = new RectOffset(3, 3, 3, 3) };
            vs.normal.background = Rounded(8, 3, new Color(0.07f, 0.05f, 0.04f, 0.6f), new Color(0, 0, 0, 0), 0);
            skin.verticalScrollbar = vs;
            var vt = new GUIStyle(skin.verticalScrollbarThumb) { fixedWidth = 8, border = new RectOffset(3, 3, 3, 3) };
            vt.normal.background = Rounded(8, 3, new Color(0.74f, 0.55f, 0.34f), new Color(0, 0, 0, 0), 0);
            skin.verticalScrollbarThumb = vt;
            skin.verticalScrollbarUpButton = new GUIStyle { fixedHeight = 0, fixedWidth = 0 };
            skin.verticalScrollbarDownButton = new GUIStyle { fixedHeight = 0, fixedWidth = 0 };

            // --- Estilos extra
            swatch = new GUIStyle(button) { border = new RectOffset(9, 9, 9, 9) };
            foreach (var st in new[] { swatch.normal, swatch.hover, swatch.active, swatch.focused,
                                       swatch.onNormal, swatch.onHover, swatch.onActive, swatch.onFocused })
                st.background = white;

            title = new GUIStyle(label)
            {
                font = fontBold, fontSize = 24, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, wordWrap = false,
            };
            title.normal.textColor = Cream;

            heading = new GUIStyle(label) { font = fontBold, fontSize = 15, fontStyle = FontStyle.Bold };
            heading.normal.textColor = new Color(0.98f, 0.78f, 0.45f);

            var field = new GUIStyle(skin.textField)
            {
                alignment = TextAnchor.MiddleCenter, fontSize = 16, fontStyle = FontStyle.Bold,
                border = new RectOffset(9, 9, 9, 9), padding = new RectOffset(8, 8, 4, 4),
            };
            var fieldBg = Rounded(32, 9, new Color(0.10f, 0.075f, 0.055f), Kraft, 2);
            var fieldFocus = Rounded(32, 9, new Color(0.16f, 0.12f, 0.085f), Orange, 2);
            field.normal.background = fieldBg; field.hover.background = fieldBg;
            field.focused.background = fieldFocus; field.active.background = fieldFocus;
            foreach (var st in new[] { field.normal, field.hover, field.focused, field.active }) st.textColor = Cream;
            skin.textField = field;

            centered = new GUIStyle(label) { alignment = TextAnchor.MiddleCenter, wordWrap = false };
            centered.normal.textColor = new Color(0.98f, 0.82f, 0.55f);

            tag = new GUIStyle(label)
            {
                alignment = TextAnchor.MiddleCenter, font = fontBold, fontSize = 17, fontStyle = FontStyle.Bold,
                border = new RectOffset(12, 12, 12, 12), padding = new RectOffset(14, 14, 5, 7), wordWrap = false,
            };
            var tagBg = Rounded(32, 11, new Color(0.13f, 0.095f, 0.07f, 0.92f), Kraft, 2);
            tag.normal.background = tagBg;
            tag.normal.textColor = Cream;

            slot = new GUIStyle(label)
            {
                alignment = TextAnchor.MiddleCenter, imagePosition = ImagePosition.ImageOnly,
                border = new RectOffset(9, 9, 9, 9), padding = new RectOffset(5, 5, 5, 5), margin = new RectOffset(3, 3, 3, 3),
            };
            slot.normal.background = Rounded(32, 9, new Color(0.10f, 0.075f, 0.055f), new Color(0.46f, 0.31f, 0.18f), 2);
            slotHot = new GUIStyle(slot);
            slotHot.normal.background = Rounded(32, 9, new Color(0.17f, 0.12f, 0.08f), Orange, 2);

            hint = new GUIStyle(label) { fontSize = 12, fontStyle = FontStyle.Italic };
            hint.normal.textColor = new Color(0.82f, 0.74f, 0.62f);
        }

        static void SetAll(GUIStyle s, Texture2D bg, Color text)
        {
            s.normal.background = bg; s.hover.background = bg; s.active.background = bg; s.focused.background = bg;
            s.normal.textColor = text; s.hover.textColor = text; s.active.textColor = text; s.focused.textColor = text;
        }

        /// <summary>Rectángulo redondeado con borde, para estilos de 9 porciones.</summary>
        static Texture2D Rounded(int size, int radius, Color fill, Color border, int borderWidth)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                hideFlags = HideFlags.HideAndDontSave, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear
            };
            var px = new Color[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    // Distancia al borde del rectángulo redondeado (negativa dentro).
                    float cx = Mathf.Max(radius - (x + 0.5f), (x + 0.5f) - (size - radius), 0f);
                    float cy = Mathf.Max(radius - (y + 0.5f), (y + 0.5f) - (size - radius), 0f);
                    float d = Mathf.Sqrt(cx * cx + cy * cy) - radius;
                    float inside = Mathf.Clamp01(0.5f - d);
                    float inner = Mathf.Clamp01(0.5f - (d + borderWidth));
                    Color c = Color.Lerp(border, fill, inner);
                    // Ligero degradado vertical para dar volumen.
                    float shade = 1f + (y / (float)size - 0.5f) * 0.10f;
                    c.r *= shade; c.g *= shade; c.b *= shade;
                    c.a = Mathf.Lerp(0f, c.a, inside);
                    px[y * size + x] = c;
                }
            tex.SetPixels(px);
            tex.Apply(false);
            return tex;
        }
    }
}
