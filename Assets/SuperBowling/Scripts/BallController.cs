using UnityEngine;

namespace SuperBowling
{
    /// <summary>The bowling ball: release, hook and reset.</summary>
    public class BallController : MonoBehaviour
    {
        public const float Radius = 0.1085f;
        private const float HookStartZ = 9f;
        private const float HookAcceleration = 0.85f;

        private Rigidbody body;
        private Material material;
        private BowlingAudio sound;
        private float spin;
        private bool rolling;
        private float laneX;

        public Vector3 Position => body.position;
        public float Speed => body.isKinematic ? 0f : body.linearVelocity.magnitude;

        public void Build(BowlingAudio audio, float offsetX = 0f)
        {
            laneX = offsetX;
            sound = audio;
            material = Art.Mat(Color.blue, 0.92f, 0.15f);
            var hole = Art.Mat(new Color(0.01f, 0.01f, 0.01f), 0.1f);

            var visual = Art.Ball(transform, "Shell", Vector3.zero, Radius * 2f, material);
            Vector3[] holes = { new Vector3(-0.2f, 1f, 0.15f), new Vector3(0.2f, 1f, 0.15f), new Vector3(0f, 1f, -0.3f) };
            foreach (var h in holes)
                Art.Ball(transform, "Finger hole", h.normalized * (Radius - 0.009f), 0.028f, hole);
            visual.transform.localPosition = Vector3.zero;

            var collider = gameObject.AddComponent<SphereCollider>();
            collider.radius = Radius;
            collider.sharedMaterial = new PhysicsMaterial("Ball")
            {
                dynamicFriction = 0.1f,
                staticFriction = 0.12f,
                bounciness = 0.25f,
                bounceCombine = PhysicsMaterialCombine.Average
            };

            body = gameObject.AddComponent<Rigidbody>();
            body.mass = 6.35f;
            body.maxAngularVelocity = 200f;
            body.angularDamping = 0f;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            body.isKinematic = true;
        }

        public void SetLook(Color color, float pounds)
        {
            material.color = color;
            body.mass = pounds * 0.4536f;
        }

        /// <summary>Holds the ball at the foul line while the player lines up.</summary>
        public void Hold(float x)
        {
            rolling = false;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            if (!body.isKinematic)
            {
                body.linearVelocity = Vector3.zero;
                body.angularVelocity = Vector3.zero;
                body.isKinematic = true;
            }
            var p = new Vector3(laneX + x, Radius + 0.001f, 0.15f);
            transform.SetPositionAndRotation(p, Quaternion.identity);
            body.position = p;
            body.rotation = Quaternion.identity;
            sound.Roll(0f);
        }

        /// <summary>Moves the ball with a bowler's hand, outside the simulation.</summary>
        public void Carry(Vector3 position)
        {
            rolling = false;
            if (!body.isKinematic)
            {
                body.linearVelocity = Vector3.zero;
                body.angularVelocity = Vector3.zero;
                body.isKinematic = true;
            }
            body.interpolation = RigidbodyInterpolation.None;
            transform.position = position;
            body.position = position;
        }

        /// <param name="aimDegrees">Heading off the lane axis; positive is right.</param>
        /// <param name="spinAmount">-1 to 1; positive hooks right.</param>
        public void Release(float speed, float aimDegrees, float spinAmount)
        {
            spin = spinAmount;
            rolling = true;
            body.isKinematic = false;
            var velocity = Quaternion.Euler(0f, aimDegrees, 0f) * Vector3.forward * speed;
            body.linearVelocity = velocity;
            body.angularVelocity = Vector3.Cross(Vector3.up, velocity) / Radius + Vector3.up * (spinAmount * 12f);
        }

        private void FixedUpdate()
        {
            if (!rolling) return;
            var p = body.position;
            bool onLane = p.y > Radius - 0.03f && p.y < Radius + 0.03f
                && Mathf.Abs(p.x - laneX) < Alley.LaneHalfWidth && p.z < Alley.HeadPinZ;

            if (onLane && p.z > HookStartZ)
            {
                float grip = Mathf.Clamp01((p.z - HookStartZ) / 4f);
                body.AddForce(Vector3.right * (spin * HookAcceleration * grip), ForceMode.Acceleration);
            }

            bool onSurface = p.y > -0.05f && p.z < Alley.LaneEndZ;
            sound.Roll(onSurface ? Mathf.Clamp01(body.linearVelocity.magnitude / 8f) : 0f);
        }
    }
}
