using UnityEngine;

namespace SuperBowling
{
    /// <summary>The lane, gutters, pit, scenery and lights. +Z runs down the lane; the foul line is z = 0.</summary>
    public class Alley : MonoBehaviour
    {
        public const float LaneHalfWidth = 0.533f;
        public const float GutterWidth = 0.235f;
        public const float HeadPinZ = 18.29f;
        public const float LaneEndZ = 19.3f;
        public const float BackZ = 20.3f;

        /// <summary>Distance between lane centres.</summary>
        public const float Spacing = (LaneHalfWidth + GutterWidth) * 2f + 0.32f;
        public const int SideLanes = 3; // on each side of the player

        /// <summary>Sign over each lane, indexed by lane number + SideLanes.</summary>
        public readonly TextMesh[] Signs = new TextMesh[SideLanes * 2 + 1];

        private GameObject[] bumpers;
        private PhysicsMaterial laneFriction, cushion, rail;
        private Material wood, approach, gutter, trim, dark, black, arrowMat;

        public void Build()
        {
            var root = transform;
            laneFriction = Friction("Lane", 0.08f, 0.1f);
            cushion = Friction("Cushion", 0.6f, 0.15f);
            rail = Friction("Rail", 0.2f, 0.5f);

            wood = Art.Mat(Color.white, 0.82f);
            wood.mainTexture = Art.Wood(39, new Color(0.93f, 0.74f, 0.46f), new Color(0.72f, 0.49f, 0.25f), 7);
            approach = Art.Mat(Color.white, 0.6f);
            approach.mainTexture = Art.Wood(39, new Color(0.78f, 0.56f, 0.32f), new Color(0.55f, 0.35f, 0.18f), 21);

            gutter = Art.Mat(new Color(0.09f, 0.09f, 0.11f), 0.55f);
            dark = Art.Mat(new Color(0.05f, 0.04f, 0.08f), 0.2f);
            trim = Art.Mat(new Color(0.12f, 0.13f, 0.2f), 0.5f);
            black = Art.Mat(new Color(0.02f, 0.02f, 0.02f), 0.05f);

            float half = LaneHalfWidth;
            float outer = half + GutterWidth;

            arrowMat = Art.Mat(new Color(0.35f, 0.12f, 0.08f), 0.8f);
            for (int n = -SideLanes; n <= SideLanes; n++)
                BuildLane(root, n * Spacing);

            BuildBumpers(root, rail);
            BuildScenery(root, wood, dark, trim, black);
            BuildLights(root);
        }

        private void BuildLane(Transform root, float x0)
        {
            float half = LaneHalfWidth;
            float outer = half + GutterWidth;

            // Playing surface (top at y = 0) and approach.
            Art.Box(root, "Lane", new Vector3(x0, -0.15f, LaneEndZ / 2f), new Vector3(half * 2f, 0.3f, LaneEndZ), wood, true, laneFriction);
            Art.Box(root, "Approach", new Vector3(x0, -0.15f, -2.3f), new Vector3(outer * 2f, 0.3f, 4.6f), approach, true, laneFriction);
            Art.Box(root, "Foul line", new Vector3(x0, 0.0005f, 0), new Vector3(half * 2f, 0.002f, 0.025f), black, false);

            for (int side = -1; side <= 1; side += 2)
            {
                Art.Box(root, "Gutter", new Vector3(x0 + side * (half + GutterWidth / 2f), -0.19f, LaneEndZ / 2f),
                    new Vector3(GutterWidth, 0.2f, LaneEndZ), gutter, true, laneFriction);
                Art.Box(root, "Divider", new Vector3(x0 + side * (outer + 0.06f), -0.08f, BackZ / 2f),
                    new Vector3(0.12f, 0.3f, BackZ), trim, true, rail);
                Art.Box(root, "Kickback", new Vector3(x0 + side * (outer + 0.06f), 0.05f, 19.05f),
                    new Vector3(0.12f, 0.7f, 2.5f), dark, true, rail);
                if (x0 == 0f) Art.Box(root, "Neon", new Vector3(x0 + side * (outer + 0.06f), 0.075f, 8.9f),
                    new Vector3(0.03f, 0.008f, 17.6f), Art.Glow(new Color(0.1f, 0.7f, 1f)), false);
            }

            // Pit behind the pin deck.
            Art.Box(root, "Pit floor", new Vector3(x0, -0.6f, (LaneEndZ + BackZ) / 2f), new Vector3(outer * 2f, 0.2f, BackZ - LaneEndZ), black, true, cushion);
            Art.Box(root, "Pit curtain", new Vector3(x0, 0.05f, BackZ + 0.1f), new Vector3(outer * 2f + 0.24f, 1.5f, 0.2f), black, true, cushion);

            // Target arrows and dots.
            for (int i = -3; i <= 3; i++)
            {
                float x = x0 + i * 0.135f;
                float z = 4.9f - Mathf.Abs(i) * 0.28f;
                Stripe(root, arrowMat, new Vector3(x - 0.014f, 0.001f, z - 0.06f), 24f, 0.14f);
                Stripe(root, arrowMat, new Vector3(x + 0.014f, 0.001f, z - 0.06f), -24f, 0.14f);
                Art.Box(root, "Dot", new Vector3(x, 0.001f, 2.1f), new Vector3(0.028f, 0.001f, 0.028f), arrowMat, false);
            }
        }

        public void SetBumpers(bool on)
        {
            foreach (var b in bumpers) b.SetActive(on);
        }

        private void BuildBumpers(Transform root, PhysicsMaterial rail)
        {
            var mat = Art.Glow(new Color(1f, 0.25f, 0.55f), 0.8f);
            bumpers = new GameObject[2];
            for (int i = 0; i < 2; i++)
            {
                float side = i == 0 ? -1f : 1f;
                bumpers[i] = Art.Box(root, "Bumper", new Vector3(side * (LaneHalfWidth + 0.03f), 0.11f, LaneEndZ / 2f),
                    new Vector3(0.05f, 0.07f, LaneEndZ), mat, true, rail);
                bumpers[i].SetActive(false);
            }
        }

        private static void Stripe(Transform root, Material mat, Vector3 position, float yaw, float length)
        {
            var s = Art.Box(root, "Arrow", position, new Vector3(0.012f, 0.001f, length), mat, false);
            s.transform.localRotation = Quaternion.Euler(0, yaw, 0);
        }

        private void BuildScenery(Transform root, Material wood, Material dark, Material trim, Material black)
        {
            var carpet = Art.Mat(new Color(0.11f, 0.05f, 0.18f), 0.05f);

            Art.Box(root, "Floor", new Vector3(0, -0.85f, 8f), new Vector3(24f, 0.1f, 34f), carpet, false);
            Art.Box(root, "Back wall", new Vector3(0, 1.5f, BackZ + 0.6f), new Vector3(24f, 6f, 0.2f), dark, false);
            for (int side = -1; side <= 1; side += 2)
                Art.Box(root, "Side wall", new Vector3(side * 7f, 1.5f, 8f), new Vector3(0.2f, 6f, 34f), dark, false);

            // Masking unit above the pins.
            float width = Spacing * 7f;
            Art.Box(root, "Masking", new Vector3(0, 1.22f, 19.35f), new Vector3(width, 0.9f, 0.1f), trim, false);
            Art.Box(root, "Masking glow", new Vector3(0, 0.765f, 19.29f), new Vector3(width, 0.025f, 0.02f), Art.Glow(new Color(1f, 0.3f, 0.6f)), false);
            Art.Label(root, "SUPER BOWLING", new Vector3(0, 1.17f, 19.29f), 0.021f, new Color(1f, 0.85f, 0.2f));
            for (int n = -SideLanes; n <= SideLanes; n++)
                if (n != 0) Signs[n + SideLanes] = Art.Label(root, "★ " + (n + 4) + " ★", new Vector3(n * Spacing, 1.1f, 19.29f), 0.018f, new Color(0.3f, 0.85f, 1f));

            // Ceiling light strips.
            var glow = Art.Glow(new Color(0.75f, 0.6f, 1f), 1.1f);
            for (int i = 0; i < 6; i++)
                Art.Box(root, "Ceiling light", new Vector3(0, 3.4f, 1f + i * 3.6f), new Vector3(10f, 0.04f, 0.12f), glow, false);
        }

        private void BuildLights(Transform root)
        {
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.36f, 0.34f, 0.42f);
            RenderSettings.skybox = null;

            var sun = new GameObject("Key light").AddComponent<Light>();
            sun.transform.SetParent(root, false);
            sun.type = LightType.Directional;
            sun.transform.rotation = Quaternion.Euler(55f, -25f, 0f);
            sun.intensity = 0.75f;
            sun.color = new Color(1f, 0.96f, 0.9f);
            sun.shadows = LightShadows.Soft;

            var deck = new GameObject("Deck light").AddComponent<Light>();
            deck.transform.SetParent(root, false);
            deck.transform.localPosition = new Vector3(0, 1.3f, 17.8f);
            deck.type = LightType.Point;
            deck.range = 4f;
            deck.intensity = 1.3f;
        }

        private static PhysicsMaterial Friction(string name, float friction, float bounce)
        {
            return new PhysicsMaterial(name)
            {
                dynamicFriction = friction,
                staticFriction = friction,
                bounciness = bounce,
                frictionCombine = PhysicsMaterialCombine.Average,
                bounceCombine = PhysicsMaterialCombine.Average
            };
        }
    }
}
