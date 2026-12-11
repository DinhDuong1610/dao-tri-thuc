using UnityEngine;

namespace DaoTriThuc.Presentation
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Animator))]
    public sealed class CharacterAnimDefaults : MonoBehaviour
    {
        public const string WalkSpeedParameter = "WalkSpeed";
        private static readonly int WalkSpeedId = Animator.StringToHash(WalkSpeedParameter);

        [field: SerializeField] public float WalkSpeed { get; private set; } = 1f;

        public void Configure(float walkSpeed) => WalkSpeed = walkSpeed;

        private void Awake()
        {
            GetComponent<Animator>().SetFloat(WalkSpeedId, WalkSpeed);
        }
    }
}
