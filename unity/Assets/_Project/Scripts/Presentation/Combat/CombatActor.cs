using System.Linq;
using UnityEngine;

namespace DaoTriThuc.Presentation.Combat
{
    public sealed class CombatActor : MonoBehaviour
    {
        private Animator animator;
        private string attack;
        private float contact;
        private float duration;
        private bool dead;
        private bool struck;
        private Vector3 origin;
        private Transform leftLeg, rightLeg;
        private Quaternion leftRest, rightRest;
        private float stride;
        public Transform Pivot { get; private set; }
        public Transform Muzzle { get; private set; }

        public static CombatActor Bind(GameObject model)
        {
            var rig = model.GetComponentInChildren<Animator>();
            var actor = (rig ? rig.gameObject : model).AddComponent<CombatActor>();
            actor.animator = rig;
            var nodes = model.GetComponentsInChildren<Transform>(true);
            actor.Pivot = nodes.FirstOrDefault(x => x.name == "turret_yaw") ?? model.transform;
            actor.Muzzle = nodes.FirstOrDefault(x => x.name == "muzzle") ?? actor.Pivot;
            if (rig)
            {
                actor.origin = rig.transform.localPosition;
                actor.leftLeg = nodes.FirstOrDefault(n => n.name == "leg_L");
                actor.rightLeg = nodes.FirstOrDefault(n => n.name == "leg_R");
                if (actor.leftLeg && actor.rightLeg)
                {
                    actor.leftRest = actor.leftLeg.localRotation;
                    actor.rightRest = actor.rightLeg.localRotation;
                }
                rig.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                foreach (var clip in rig.runtimeAnimatorController.animationClips)
                {
                    var hit = clip.events.FirstOrDefault(x => x.functionName == "OnHit" || x.functionName == "OnHitFrame");
                    if (hit == null) continue;
                    actor.attack = clip.name.Contains("Melee") ? "Attack_Melee" :
                        clip.name.Contains("Smash") ? "Attack_Smash" : "Attack";
                    actor.contact = hit.time;
                    actor.duration = clip.length;
                    break;
                }
            }
            return actor;
        }

        public void Face(Vector3 direction, bool smooth = false)
        {
            direction.y = 0;
            if (direction.sqrMagnitude > 0.000001f)
                Pivot.rotation = smooth ? Quaternion.RotateTowards(Pivot.rotation,
                    Quaternion.LookRotation(direction), 620 * Time.deltaTime) : Quaternion.LookRotation(direction);
        }

        public void Motion(bool moving, float time, float speed)
        {
            if (!animator || dead) return;
            animator.speed = speed;
            // Robot controllers have no run clip. Pose the rigid leg bones after the idle clip.
            stride = moving ? Mathf.Sin(time * 13) * 32 : 0;
            if (attack != "Attack_Smash" && animator.transform != Pivot)
                animator.transform.localPosition = origin + Vector3.up *
                    (moving ? Mathf.Abs(Mathf.Sin(time * 10)) * 0.09f : 0);
        }

        private void LateUpdate()
        {
            if (dead || !leftLeg || !rightLeg || !animator.GetCurrentAnimatorStateInfo(0).IsName("Idle")) return;
            var swing = Quaternion.AngleAxis(stride, Pivot.right);
            leftLeg.rotation = swing * leftLeg.parent.rotation * leftRest;
            rightLeg.rotation = Quaternion.Inverse(swing) * rightLeg.parent.rotation * rightRest;
        }

        public void Strike()
        {
            if (!animator || dead || attack == null) return;
            struck = false;
            // Enter just before the authored event, then cross it synchronously.
            float step = Mathf.Min(contact, 0.01f);
            animator.Play("Base Layer." + attack, 0, (contact - step) / duration);
            animator.Update(0);
            animator.Update(step + 0.001f);
            if (!struck) Debug.LogWarning("Combat contact event missing: " + attack, this);
        }

        public void OnHit() => struck = true;
        public void OnHitFrame() => OnHit();

        public void Die()
        {
            if (dead) return;
            dead = true;
            if (animator) animator.Play("Base Layer.Die", 0, 0);
        }
    }
}
