using UnityEngine;

namespace Tsukikage
{
    /// <summary>
    /// 不依赖骨骼的连贯待机动作：呼吸、轻微摇摆、说话点头。
    /// 作为 SkinnedMeshRenderer 包围盒异常时的稳定兜底，所有 PMX/GLB/OBJ 角色都能动。
    /// </summary>
    public class CharacterAnimator3D : MonoBehaviour
    {
        private Vector3 _basePos;
        private Vector3 _baseScale;
        private Quaternion _baseRot;
        private float _phase;
        private float _amplitude = 1f;
        private float _lean;
        private float _nod;
        private float _speed = 1f;
        private bool _ready;

        public void Initialize(Transform t)
        {
            _basePos = t.localPosition;
            _baseScale = t.localScale;
            _baseRot = t.localRotation;
            _phase = Random.value * 6.283f;
            _ready = true;
        }

        public void SetMood(string mood)
        {
            if (!_ready) return;
            switch (mood)
            {
                case "happy": _amplitude = 1.7f; _lean = 2.2f; _nod = 2.8f; _speed = 1.35f; break;
                case "sad": _amplitude = 0.55f; _lean = -2.4f; _nod = -1.5f; _speed = 0.72f; break;
                case "angry": _amplitude = 1.25f; _lean = 2.0f; _nod = 1.2f; _speed = 1.5f; break;
                case "shy": _amplitude = 0.8f; _lean = -1.8f; _nod = -1.0f; _speed = 0.9f; break;
                case "surprised": _amplitude = 1.5f; _lean = 1.2f; _nod = 2.4f; _speed = 1.6f; break;
                default: _amplitude = 1f; _lean = 0.8f; _nod = 1.2f; _speed = 1f; break;
            }
        }

        private void LateUpdate()
        {
            if (!_ready) return;
            float t = Time.time * _speed + _phase;
            float breathe = Mathf.Sin(t * 1.65f) * 0.006f * _amplitude;
            float sway = Mathf.Sin(t * 0.72f) * _lean;
            float nod = Mathf.Sin(t * 1.18f + 0.7f) * _nod;

            transform.localPosition = _basePos + new Vector3(0f, breathe * 0.7f, 0f);
            transform.localScale = new Vector3(_baseScale.x, _baseScale.y * (1f + breathe), _baseScale.z);
            transform.localRotation = _baseRot * Quaternion.Euler(nod * 0.55f, sway * 0.35f, sway * 0.4f);
        }
    }
}
