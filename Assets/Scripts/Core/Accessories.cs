using System.Collections.Generic;
using UnityEngine;

namespace CardboardPets.Core
{
    /// <summary>Un accesorio recortado por el jugador: solo la forma (centrada, dimensión mayor = 1) y su grosor.</summary>
    public class AccessoryData
    {
        public string Name;
        public Vector2[] Polygon;            // CCW, centrado en el centro de su caja, dimensión mayor = 1
        public float Thickness = 0.1f;       // en unidades del accesorio (se escala con él)
    }

    /// <summary>Un accesorio pegado sobre una criatura: qué pieza es y su posición/giro/escala en el espacio de la criatura.</summary>
    public class PlacedAccessory
    {
        public AccessoryData Data;
        public Vector3 Position;
        public Quaternion Rotation = Quaternion.identity;
        public Vector3 Scale = Vector3.one;

        public PlacedAccessory Clone() =>
            new PlacedAccessory { Data = Data, Position = Position, Rotation = Rotation, Scale = Scale };
    }

    /// <summary>
    /// Puente entre escenas: la biblioteca de piezas recortadas en la escena de accesorios y los accesorios
    /// ya pegados a la criatura que se está personalizando. Cambiar la forma de la criatura los descarta.
    /// </summary>
    public static class AccessoryStore
    {
        static readonly List<AccessoryData> library = new List<AccessoryData>();
        static readonly List<PlacedAccessory> placed = new List<PlacedAccessory>();
        static int counter;

        public static IReadOnlyList<AccessoryData> Library => library;
        public static List<PlacedAccessory> Placed => placed;

        public static string NextDefaultName() => "Accesorio " + (counter + 1);

        /// <summary>Normaliza el polígono recortado (centro de su caja en el origen, mayor dimensión 1) y lo guarda.</summary>
        public static AccessoryData Add(IList<Vector2> polygon, string name = null)
        {
            Rect b = PolygonUtils.Bounds(polygon);
            float k = 1f / Mathf.Max(b.width, b.height, 1e-4f);
            var list = new List<Vector2>(polygon.Count);
            foreach (var pt in polygon) list.Add((pt - b.center) * k);
            PolygonUtils.EnsureCounterClockwise(list);          // la extrusión espera sentido antihorario
            var pts = list.ToArray();

            counter++;
            var data = new AccessoryData
            {
                Name = string.IsNullOrWhiteSpace(name) ? "Accesorio " + counter : name.Trim(),
                Polygon = pts,
            };
            library.Add(data);
            return data;
        }

        public static void ClearPlaced() => placed.Clear();
    }

    /// <summary>Marca el objeto de un accesorio pegado y limpia su malla al destruirse.</summary>
    public class AccessoryInstance : MonoBehaviour
    {
        public PlacedAccessory Placed;
        Mesh mesh;

        public void Bind(PlacedAccessory p, Mesh m) { Placed = p; mesh = m; }

        /// <summary>Copia el transform actual al dato (lo que se guarda y viaja a la mesa).</summary>
        public void Sync()
        {
            if (Placed == null) return;
            Placed.Position = transform.localPosition;
            Placed.Rotation = transform.localRotation;
            Placed.Scale = transform.localScale;
        }

        void OnDestroy() { if (mesh != null) Scenery.Kill(mesh); }
    }

    /// <summary>Construye el objeto 3D (lámina de cartón extruida) de un accesorio.</summary>
    public static class AccessoryView
    {
        static Material face, edge;

        static void EnsureMaterials()
        {
            if (face == null) face = CardboardTextures.LitMaterial(CardboardTextures.CreateFace(256, 21));
            if (edge == null) edge = CardboardTextures.LitMaterial(CardboardTextures.CreateEdge());
        }

        public static GameObject Create(PlacedAccessory p, Transform parent, bool withCollider)
        {
            EnsureMaterials();
            var go = new GameObject(p.Data.Name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = p.Position;
            go.transform.localRotation = p.Rotation;
            go.transform.localScale = p.Scale;

            var mesh = CardboardMeshBuilder.Build(new List<Vector2>(p.Data.Polygon), p.Data.Thickness, 0.3f);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterials = new[] { face, edge, face };
            if (withCollider) go.AddComponent<MeshCollider>().sharedMesh = mesh;
            go.AddComponent<AccessoryInstance>().Bind(p, mesh);
            return go;
        }
    }
}
