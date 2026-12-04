using UnityEngine;

namespace CardboardPets.Core
{
    /// <summary>Sombra circular suave sobre el suelo, para dar sensación de altura a objetos en el aire.</summary>
    public static class BlobShadow
    {
        static Texture2D tex;

        public static GameObject Create(string name = "BlobShadow")
        {
            if (tex == null) tex = CardboardTextures.CreateRadialSoft(64);
            var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
            go.name = name;
            Object.Destroy(go.GetComponent<Collider>());
            go.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            var mat = new Material(Shader.Find("Sprites/Default")) { mainTexture = tex, color = new Color(0, 0, 0, 0.4f) };
            go.GetComponent<Renderer>().sharedMaterial = mat;
            go.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return go;
        }

        public static void Place(GameObject shadow, Vector3 center, float radius, float alpha)
        {
            shadow.transform.position = center;
            shadow.transform.localScale = new Vector3(radius * 2f, radius * 2f, 1f);
            var mat = shadow.GetComponent<Renderer>().sharedMaterial;
            mat.color = new Color(0, 0, 0, alpha);
        }
    }
}
