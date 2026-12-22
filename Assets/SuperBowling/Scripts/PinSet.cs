using System.Collections.Generic;
using UnityEngine;

namespace SuperBowling
{
    /// <summary>The ten pins: creation, racking, counting and sweeping.</summary>
    public class PinSet : MonoBehaviour
    {
        private const float Spacing = 0.3048f;
        private static readonly float Row = Spacing * Mathf.Sqrt(3f) / 2f;

        /// <summary>Regulation spots, pin 1 to pin 10.</summary>
        public static readonly Vector3[] Spots = BuildSpots();

        private static readonly Vector2[] Profile =
        {
            new Vector2(0.028f, 0f), new Vector2(0.038f, 0.02f), new Vector2(0.052f, 0.057f),
            new Vector2(0.0605f, 0.112f), new Vector2(0.056f, 0.16f), new Vector2(0.042f, 0.2f),
            new Vector2(0.028f, 0.235f), new Vector2(0.0245f, 0.247f), new Vector2(0.0235f, 0.256f),
            new Vector2(0.0245f, 0.265f), new Vector2(0.026f, 0.274f), new Vector2(0.031f, 0.31f),
            new Vector2(0.032f, 0.345f), new Vector2(0.025f, 0.368f), new Vector2(0.012f, 0.379f),
            new Vector2(0.001f, 0.381f)
        };

        private static Mesh visualMesh;

        public static Mesh VisualMesh
        {
            get
            {
                // Bands 6 and 9 are the two red neck stripes.
                if (visualMesh == null) visualMesh = Art.Lathe(Profile, 28, 2, i => i == 6 || i == 9 ? 1 : 0);
                return visualMesh;
            }
        }

        private readonly Rigidbody[] bodies = new Rigidbody[10];

        private float laneX;

        /// <summary>Regulation spot of a pin in this set's lane.</summary>
        public Vector3 Spot(int index) => Spots[index] + Vector3.right * laneX;

        public void Build(BowlingAudio audio, float offsetX = 0f)
        {
            laneX = offsetX;
            Vector2[] hullProfile =
            {
                Profile[0], Profile[2], Profile[3], Profile[5], Profile[7], Profile[12], Profile[14]
            };
            var hull = Art.Lathe(hullProfile, 12, 1, i => 0);
            var physics = new PhysicsMaterial("Pin")
            {
                dynamicFriction = 0.3f,
                staticFriction = 0.4f,
                bounciness = 0.3f,
                bounceCombine = PhysicsMaterialCombine.Average
            };
            var white = Art.Mat(new Color(0.96f, 0.95f, 0.9f), 0.75f);
            var red = Art.Mat(new Color(0.85f, 0.05f, 0.05f), 0.75f);

            for (int i = 0; i < 10; i++)
            {
                var go = new GameObject("Pin " + (i + 1));
                go.transform.SetParent(transform, false);
                go.transform.position = Spot(i);
                go.AddComponent<MeshFilter>().sharedMesh = VisualMesh;
                go.AddComponent<MeshRenderer>().sharedMaterials = new[] { white, red };

                var collider = go.AddComponent<MeshCollider>();
                collider.sharedMesh = hull;
                collider.convex = true;
                collider.sharedMaterial = physics;

                var body = go.AddComponent<Rigidbody>();
                body.mass = 1.65f;
                body.centerOfMass = new Vector3(0f, 0.13f, 0f);
                body.angularDamping = 0.1f;
                body.interpolation = RigidbodyInterpolation.Interpolate;
                body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
                bodies[i] = body;

                go.AddComponent<PinSound>().Audio = audio;
            }
        }

        public void Rack()
        {
            for (int i = 0; i < 10; i++) Place(bodies[i], Spot(i));
        }

        public bool IsStanding(int index)
        {
            var body = bodies[index];
            if (!body.gameObject.activeSelf) return false;
            var p = body.position;
            return body.transform.up.y > 0.93f && p.y > -0.04f && p.y < 0.04f
                && Mathf.Abs(p.x - laneX) < Alley.LaneHalfWidth && p.z < Alley.LaneEndZ;
        }

        public int StandingCount()
        {
            int count = 0;
            for (int i = 0; i < 10; i++)
                if (IsStanding(i)) count++;
            return count;
        }

        public List<Vector3> StandingPositions()
        {
            var list = new List<Vector3>();
            for (int i = 0; i < 10; i++)
                if (IsStanding(i)) list.Add(bodies[i].position);
            return list;
        }

        public bool AllStill()
        {
            foreach (var b in bodies)
                if (b.gameObject.activeSelf && !b.IsSleeping() && b.position.y > -0.3f
                    && (b.linearVelocity.sqrMagnitude > 0.003f || b.angularVelocity.sqrMagnitude > 0.05f))
                    return false;
            return true;
        }

        public Vector3 PositionOf(int index)
        {
            var p = bodies[index].position;
            return new Vector3(p.x, 0f, p.z);
        }

        /// <summary>Hands a pin to the pinsetter: upright at the position, not simulated.</summary>
        public void Hold(int index, Vector3 position)
        {
            var body = bodies[index];
            body.gameObject.SetActive(true);
            if (!body.isKinematic)
            {
                body.linearVelocity = Vector3.zero;
                body.angularVelocity = Vector3.zero;
            }
            body.interpolation = RigidbodyInterpolation.None;
            body.collisionDetectionMode = CollisionDetectionMode.Discrete;
            body.isKinematic = true;
            body.transform.SetPositionAndRotation(position, Quaternion.identity);
            body.position = position;
            body.rotation = Quaternion.identity;
        }

        public void Carry(int index, Vector3 position)
        {
            bodies[index].transform.position = position;
        }

        /// <summary>Stands a pin on the deck and lets physics have it again.</summary>
        public void Set(int index, Vector3 spot) => Place(bodies[index], spot);

        public void RemoveAllExcept(List<int> keep)
        {
            for (int i = 0; i < 10; i++)
                if (!keep.Contains(i)) bodies[i].gameObject.SetActive(false);
        }

        private static void Place(Rigidbody body, Vector3 spot)
        {
            body.gameObject.SetActive(true);
            if (!body.isKinematic)
            {
                body.linearVelocity = Vector3.zero;
                body.angularVelocity = Vector3.zero;
            }
            body.isKinematic = true;
            spot.y = 0.0005f;
            body.transform.SetPositionAndRotation(spot, Quaternion.identity);
            body.position = spot;
            body.rotation = Quaternion.identity;
            Physics.SyncTransforms();
            body.isKinematic = false;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            body.Sleep();
        }

        private static Vector3[] BuildSpots()
        {
            var spots = new Vector3[10];
            int n = 0;
            for (int row = 0; row < 4; row++)
                for (int k = 0; k <= row; k++)
                    spots[n++] = new Vector3((k - row / 2f) * Spacing, 0f, Alley.HeadPinZ + row * Row);
            return spots;
        }
    }

    /// <summary>Clack when a pin is hit hard enough.</summary>
    public class PinSound : MonoBehaviour
    {
        public BowlingAudio Audio;

        private void OnCollisionEnter(Collision collision)
        {
            float speed = collision.relativeVelocity.magnitude;
            if (speed > 0.35f && Audio != null) Audio.Clack(Mathf.Clamp01(speed / 5f));
        }
    }
}
