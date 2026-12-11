using UnityEngine;

namespace DaoTriThuc.Presentation
{
    [DisallowMultipleComponent]
    public sealed class ArtDisplayMotion : MonoBehaviour
    {
        [SerializeField] private Vector3 localAxis = Vector3.forward;
        [SerializeField] private float degreesPerSecond;
        [SerializeField] private float swayDegrees;
        private Quaternion rest;
        private float startTime;

        public void Configure(Vector3 axis, float spinSpeed, float sway)
        {
            localAxis = axis;
            degreesPerSecond = spinSpeed;
            swayDegrees = sway;
        }

        private void Awake() => rest = transform.localRotation;

        private void OnEnable() => startTime = Time.time;

        private void Update()
        {
            float elapsed = Time.time - startTime;
            float angle = elapsed * degreesPerSecond + Mathf.Sin(elapsed * 2f) * swayDegrees;
            transform.localRotation = rest * Quaternion.AngleAxis(angle % 360f, localAxis);
        }
    }
}
