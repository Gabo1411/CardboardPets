using UnityEngine;

namespace CardboardPets.Core
{
    /// <summary>Activa el modo alambre de la cámara (pipeline integrado) para inspeccionar la topología.</summary>
    [RequireComponent(typeof(Camera))]
    public class WireframeCamera : MonoBehaviour
    {
        public bool wireframe;
        void OnPreRender() { GL.wireframe = wireframe; }
        void OnPostRender() { GL.wireframe = false; }
    }
}
