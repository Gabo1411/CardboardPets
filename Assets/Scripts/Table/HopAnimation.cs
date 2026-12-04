using UnityEngine;

namespace CardboardPets.Table
{
    /// <summary>
    /// Curvas del salto "de juguete". Un salto dura p = 0..1:
    /// [0, Anticipation) se agacha, luego va por el aire, y los últimos Landing amortigua el aterrizaje.
    /// Todas las funciones son puras y continuas en las fronteras entre fases.
    /// </summary>
    public static class HopAnimation
    {
        public const float Anticipation = 0.14f;
        public const float Landing = 0.18f;
        public const float CrouchSquash = 0.86f;   // escala Y al agacharse
        public const float StretchSquash = 1.10f;  // escala Y al despegar/en el aire

        /// <summary>0 durante la anticipación y el aterrizaje; 0..1 mientras está en el aire.</summary>
        public static float AirT(float p) =>
            Mathf.Clamp01((p - Anticipation) / (1f - Anticipation - Landing));

        /// <summary>Altura sobre el suelo: parábola durante la fase aérea.</summary>
        public static float Height(float p, float maxHeight)
        {
            float q = AirT(p);
            return maxHeight * 4f * q * (1f - q);
        }

        /// <summary>Escala vertical (el ancho compensa para conservar volumen).</summary>
        public static float Squash(float p)
        {
            p = Mathf.Clamp01(p);
            if (p < Anticipation)
                return 1f - (1f - CrouchSquash) * Mathf.Sin(p / Anticipation * Mathf.PI * 0.5f);

            float landStart = 1f - Landing;
            if (p < landStart)
            {
                float q = AirT(p);
                return Mathf.Lerp(CrouchSquash, StretchSquash, Mathf.Sin(q * Mathf.PI * 0.5f));
            }

            float t = (p - landStart) / Landing;
            return Mathf.Lerp(StretchSquash, 1f, t) - 0.16f * Mathf.Sin(t * Mathf.PI);
        }

        /// <summary>Forma del tambaleo lateral (0 al empezar y al terminar el salto).</summary>
        public static float RollShape(float p) => Mathf.Sin(Mathf.Clamp01(p) * Mathf.PI);

        public static float EaseOutBack(float t)
        {
            t = Mathf.Clamp01(t);
            const float c1 = 1.70158f, c3 = c1 + 1f;
            float u = t - 1f;
            return 1f + c3 * u * u * u + c1 * u * u;
        }
    }
}
