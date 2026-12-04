using System.Collections.Generic;
using CardboardPets.Core;
using UnityEngine;

namespace CardboardPets.Workshop
{
    /// <summary>
    /// Un cúter (estilete) en 3D para recortar el cartón: cuerpo amarillo con agarre de goma, corredera
    /// y hoja de acero con la punta cortada en ángulo. Se inclina con la punta apoyada en el cartón; al
    /// no estar cortando queda levantado y, al presionar, "se hunde" hasta tocar. Lleva su propia nube
    /// de virutas de cartón. Vista ortográfica cenital: la punta apunta hacia +X local.
    /// </summary>
    public class CardKnife
    {
        const float Scale = 0.95f;
        const float TipZ = -0.35f;            // altura (z) de la punta apoyada
        const float LiftHeight = 1.1f;        // cuánto sube en el aire cuando no corta
        const float PitchDown = 38f;          // inclinación al cortar
        const float PitchUp = 58f;            // inclinación en el aire

        readonly Transform root, tilt;
        readonly ParticleSystem dust;
        float press;                           // 0 = en el aire, 1 = apoyado
        float time;

        public CardKnife(Transform parent)
        {
            root = new GameObject("CardKnife").transform;
            root.SetParent(parent, false);
            tilt = new GameObject("Tilt").transform;
            tilt.SetParent(root, false);
            Build(tilt);
            dust = BuildDust(parent);
            SetVisible(false);
        }

        public void SetVisible(bool visible)
        {
            if (root.gameObject.activeSelf != visible) root.gameObject.SetActive(visible);
            if (!visible) SetDust(false);
        }

        /// <summary>
        /// tip = punta de la hoja (donde corta); dir = hacia dónde avanza; pressing = botón apretado;
        /// moving = avanzando sobre la línea (suelta virutas).
        /// </summary>
        public void Place(Vector2 tip, Vector2 dir, bool pressing, bool moving, float dt)
        {
            dir = dir.sqrMagnitude < 1e-6f ? Vector2.right : dir.normalized;
            time += dt;
            press = Mathf.MoveTowards(press, pressing ? 1f : 0f, dt * (pressing ? 9f : 5f));
            float e = press * press * (3f - 2f * press);

            // Al cortar vibra apenas, como la hoja rozando la fibra del cartón.
            float tremble = pressing && moving ? 0.012f : 0f;
            Vector2 jit = new Vector2(Mathf.Sin(time * 71f), Mathf.Cos(time * 83f)) * tremble;

            float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
            root.position = new Vector3(tip.x + jit.x, tip.y + jit.y, TipZ - (1f - e) * LiftHeight);
            root.rotation = Quaternion.Euler(0f, 0f, angle);
            root.localScale = Vector3.one * Scale;
            // Mango hacia la cámara (-Z): giro negativo sobre el eje Y local.
            tilt.localRotation = Quaternion.Euler(0f, -Mathf.Lerp(PitchUp, PitchDown, e), 0f);

            SetDust(pressing && moving);
            dust.transform.position = new Vector3(tip.x, tip.y, TipZ - 0.05f);
        }

        void SetDust(bool on)
        {
            var em = dust.emission;
            em.rateOverTime = on ? 55f : 0f;
        }

        // ------------------------------------------------------------------ Modelo

        static void Build(Transform parent)
        {
            var steel = Scenery.Lit(new Color(0.80f, 0.82f, 0.86f), 0.85f);
            steel.SetFloat("_Metallic", 0.35f);
            var dark = Scenery.Lit(new Color(0.22f, 0.23f, 0.26f), 0.5f);
            var body = Scenery.Lit(new Color(0.98f, 0.76f, 0.10f), 0.55f);
            var rubber = Scenery.Lit(new Color(0.11f, 0.11f, 0.12f), 0.25f);
            var silver = Scenery.Lit(new Color(0.70f, 0.72f, 0.76f), 0.7f);

            // Hoja: trapecio con la punta en ángulo, extruido fino (CCW).
            var blade = new GameObject("Blade");
            blade.transform.SetParent(parent, false);
            var poly = new List<Vector2>
            {
                new Vector2(0f, 0f), new Vector2(-0.5f, 0.44f), new Vector2(-1.9f, 0.44f), new Vector2(-1.9f, 0f)
            };
            blade.AddComponent<MeshFilter>().sharedMesh = CardboardMeshBuilder.Build(poly, 0.035f, 1f);
            blade.AddComponent<MeshRenderer>().sharedMaterials = new[] { steel, steel, steel };

            // Marcas para partir la hoja
            for (int i = 0; i < 3; i++)
                Scenery.Box("Snap" + i, parent, new Vector3(-0.85f - i * 0.38f, 0.22f, -0.012f), new Vector3(0.025f, 0.44f, 0.04f), dark);

            // Cuerpo (la hoja asoma por delante) y agarre de goma
            Scenery.Box("Body", parent, new Vector3(-2.95f, 0.22f, -0.02f), new Vector3(2.2f, 0.56f, 0.34f), body);
            Scenery.Box("Nose", parent, new Vector3(-1.78f, 0.22f, -0.02f), new Vector3(0.3f, 0.5f, 0.30f), dark);
            Scenery.Box("Grip", parent, new Vector3(-3.55f, 0.22f, -0.02f), new Vector3(1.0f, 0.585f, 0.355f), rubber);
            for (int i = 0; i < 4; i++)
                Scenery.Box("GripRib" + i, parent, new Vector3(-3.2f - i * 0.22f, 0.22f, -0.2f), new Vector3(0.07f, 0.6f, 0.03f), body);

            // Corredera plateada con botón
            Scenery.Box("Rail", parent, new Vector3(-2.7f, 0.22f, -0.19f), new Vector3(1.0f, 0.12f, 0.03f), silver);
            Scenery.Box("Slider", parent, new Vector3(-2.55f, 0.22f, -0.23f), new Vector3(0.3f, 0.2f, 0.06f), dark);
        }

        static ParticleSystem BuildDust(Transform parent)
        {
            var go = new GameObject("CutDust");
            go.transform.SetParent(parent, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ps.main;
            main.loop = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.25f, 0.55f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.4f, 1.3f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.03f, 0.075f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.95f, 0.78f, 0.52f), new Color(0.72f, 0.52f, 0.30f));
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 60;

            var emission = ps.emission;
            emission.rateOverTime = 0f;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 0.05f;

            var col = ps.colorOverLifetime;
            col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                      new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.8f, 0.5f), new GradientAlphaKey(0f, 1f) });
            col.color = g;

            var rend = go.GetComponent<ParticleSystemRenderer>();
            rend.sharedMaterial = new Material(Shader.Find("Sprites/Default")) { mainTexture = CardboardTextures.CreateRadialSoft(16) };
            rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            ps.Play();
            return ps;
        }
    }
}
