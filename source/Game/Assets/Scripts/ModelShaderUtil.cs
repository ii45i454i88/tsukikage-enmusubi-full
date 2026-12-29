using UnityEngine;

namespace Tsukikage
{
    public static class ModelShaderUtil
    {
        private static Shader _cached;

        public static Shader CharacterShader()
        {
            if (_cached != null) return _cached;
            _cached = Resources.Load<Shader>("Shaders/Character3D");
            if (_cached == null) _cached = Shader.Find("Tsukikage/Character3D");
            if (_cached == null) _cached = Shader.Find("Standard");
            if (_cached == null) _cached = Shader.Find("Unlit/Texture");
            if (_cached == null) _cached = Shader.Find("Diffuse");
            return _cached;
        }
    }
}
