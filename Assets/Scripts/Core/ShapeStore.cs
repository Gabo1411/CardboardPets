using System.Collections.Generic;
using UnityEngine;

namespace CardboardPets.Core
{
    /// <summary>
    /// Puente entre escenas: el taller deja aquí el último recorte válido (polígono CCW)
    /// y los demás prototipos lo recogen. Cambiar o borrar la forma descarta también la pintura.
    /// </summary>
    public static class ShapeStore
    {
        public static List<Vector2> Current { get; private set; }
        public static bool HasShape => Current != null && Current.Count >= 3;

        public static void Set(IList<Vector2> polygon)
        {
            Current = new List<Vector2>(polygon);
            PaintStore.Clear();
            AccessoryStore.ClearPlaced();
        }

        public static void Clear()
        {
            Current = null;
            PaintStore.Clear();
            AccessoryStore.ClearPlaced();
        }
    }

    /// <summary>Pintura de la pieza actual: capa editable + textura final ya compuesta sobre el cartón.</summary>
    public static class PaintStore
    {
        public static Color32[] Layer { get; private set; }
        public static int Size { get; private set; }
        public static Texture2D Final { get; private set; }
        public static bool HasPaint => Final != null;

        public static void Save(Color32[] layer, int size, Texture2D final)
        {
            Layer = (Color32[])layer.Clone();
            Size = size;
            Final = final;
        }

        public static void Clear()
        {
            Layer = null;
            Size = 0;
            Final = null;
        }
    }
}
