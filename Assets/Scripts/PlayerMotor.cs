using UnityEngine;

namespace Hellgate
{
    [RequireComponent(typeof(CharacterController))]
    public sealed class PlayerMotor : MonoBehaviour
    {
        [SerializeField, Min(0.1f)] float moveSpeed = 7f;
        [SerializeField, Min(0.1f)] float sprintSpeed = 10f;
        [SerializeField, Min(0.1f)] float groundAcceleration = 45f;
        [SerializeField, Min(0.1f)] float groundDeceleration = 80f;
        [SerializeField, Min(0.1f)] float turnAcceleration = 95f;
        [SerializeField, Min(0.1f)] float airAcceleration = 12f;
        [SerializeField, Min(0.1f)] float jumpHeight = 1.2f;
        [SerializeField, Min(0.1f)] float gravity = 25f;
        CharacterController controller;
        Vector3 horizontalVelocity;
        float verticalVelocity;
        float groundedAge = float.PositiveInfinity;
        float jumpBuffer;
        bool jumpConsumed;
        public float Speed { get; private set; }
        public float LandingSpeed { get; private set; }

        public float ConsumeLandingSpeed()
        {
            float value = LandingSpeed;
            LandingSpeed = 0;
            return value;
        }

        public void ResetMotion()
        {
            horizontalVelocity = Vector3.zero;
            verticalVelocity = 0;
            groundedAge = float.PositiveInfinity;
            jumpBuffer = 0;
            jumpConsumed = false;
            Speed = 0;
            LandingSpeed = 0;
        }

        // Input-independent so the same collision behaviour can be checked in the Editor.
        public void Move(Vector2 input, bool sprint, bool jump, float deltaTime)
        {
            if (deltaTime <= 0) return;
            if (controller == null) controller = GetComponent<CharacterController>();
            bool grounded = controller.isGrounded;
            LandingSpeed = 0;
            if (grounded && verticalVelocity <= 0) { groundedAge = 0; jumpConsumed = false; }
            else groundedAge += deltaTime;
            jumpBuffer = jump ? 0.12f : Mathf.Max(0, jumpBuffer - deltaTime);
            var direction = transform.right * input.x + transform.forward * input.y;
            var target = Vector3.ClampMagnitude(direction, 1) * (sprint ? sprintSpeed : moveSpeed);
            float acceleration = groundAcceleration;
            if (input.sqrMagnitude < 0.001f) acceleration = groundDeceleration;
            else if (Vector3.Dot(horizontalVelocity, target) < 0) acceleration = turnAcceleration;
            // Keep momentum when no air input is supplied; steering remains deliberately limited.
            if (grounded || input.sqrMagnitude > 0.001f)
                horizontalVelocity = Vector3.MoveTowards(horizontalVelocity, target,
                    (grounded ? acceleration : airAcceleration) * deltaTime);

            if (grounded && verticalVelocity < 0) verticalVelocity = -4f;
            if (jumpBuffer > 0 && groundedAge <= 0.1f && !jumpConsumed)
            {
                verticalVelocity = Mathf.Sqrt(2 * gravity * jumpHeight);
                jumpBuffer = 0;
                jumpConsumed = true;
            }
            verticalVelocity -= gravity * deltaTime;
            Vector3 before = transform.position;
            var collisions = controller.Move((horizontalVelocity + Vector3.up * verticalVelocity) * deltaTime);
            Vector3 displacement = transform.position - before;
            Speed = new Vector2(displacement.x, displacement.z).magnitude / deltaTime;
            if ((collisions & CollisionFlags.Above) != 0 && verticalVelocity > 0) verticalVelocity = 0;
            if ((collisions & CollisionFlags.Below) != 0 && verticalVelocity < 0)
            {
                if (!grounded) LandingSpeed = -verticalVelocity;
                verticalVelocity = -4f;
            }
        }
    }
}
