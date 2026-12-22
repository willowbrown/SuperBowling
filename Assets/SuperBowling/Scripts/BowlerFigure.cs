using UnityEngine;

namespace SuperBowling
{
    /// <summary>A person built from simple shapes, with hips, knees, shoulders and elbows that bend.</summary>
    public partial class BowlerFigure : MonoBehaviour
    {
        private const float Thigh = 0.44f;
        private const float Shin = 0.43f;
        private const float Ankle = 0.075f;
        private const float UpperArm = 0.3f;
        private const float Forearm = 0.27f;
        private const float Grip = 0.12f;          // wrist to the centre of a held ball
        public const float ShoulderWidth = 0.195f;  // from the spine to the bowling shoulder

        private enum Hair { Tousled, Swept, Long, Curly, Bun, Cap }

        private struct Look
        {
            public Color Skin, HairColor, Shirt, Trousers, Shoes, Trim;
            public Hair Style;
            public float Height, Build;
            public bool Beard;
        }

        // Skin, hair and shirt colours follow the face pictures. Order: John, Joan, Alex, Wendy, Fred, Alice.
        private static readonly Look[] Looks =
        {
            New(Rgb(200, 140, 121), Rgb(78, 50, 30), Rgb(178, 42, 40), Rgb(45, 70, 120), Rgb(120, 30, 30), Hair.Tousled, 1.04f, 1.06f, false, Rgb(28, 28, 32)),
            New(Rgb(202, 142, 123), Rgb(112, 102, 94), Rgb(38, 160, 170), Rgb(35, 35, 42), Rgb(215, 215, 205), Hair.Curly, 0.95f, 0.92f, false, Rgb(30, 30, 34)),
            New(Rgb(206, 147, 129), Rgb(172, 170, 168), Rgb(28, 30, 40), Rgb(150, 125, 90), Rgb(60, 35, 20), Hair.Swept, 1.03f, 1.1f, true, Rgb(30, 120, 215)),
            New(Rgb(219, 159, 140), Rgb(200, 164, 108), Rgb(112, 46, 160), Rgb(55, 85, 140), Rgb(30, 60, 140), Hair.Long, 0.94f, 0.88f, false, Rgb(30, 28, 36)),
            New(Rgb(197, 140, 118), Rgb(92, 88, 86), Rgb(30, 32, 34), Rgb(70, 72, 80), Rgb(150, 40, 30), Hair.Cap, 1.0f, 1.12f, true, Rgb(110, 200, 60)),
            New(Rgb(219, 160, 139), Rgb(26, 20, 20), Rgb(200, 72, 125), Rgb(40, 45, 75), Rgb(235, 235, 235), Hair.Bun, 0.93f, 0.89f, false, Rgb(30, 28, 32))
        };

        private static readonly Vector2[] ShirtShape =
        {
            new Vector2(0.14f, 0f), new Vector2(0.132f, 0.12f), new Vector2(0.155f, 0.25f),
            new Vector2(0.182f, 0.38f), new Vector2(0.185f, 0.46f), new Vector2(0.14f, 0.52f),
            new Vector2(0.06f, 0.55f), new Vector2(0.001f, 0.555f)
        };

        private Transform hips, torso, head;
        private Transform leftThigh, leftKnee, rightThigh, rightKnee;
        private Transform leftShoulder, leftElbow, rightShoulder, rightElbow;

        public Vector3 HeadPosition => head.TransformPoint(new Vector3(0f, 0.09f, 0f));

        /// <summary>Where a ball held in the bowling hand sits.</summary>
        public Vector3 HandPosition => rightElbow.TransformPoint(new Vector3(0f, -Forearm - Grip, 0f));

        /// <summary>
        /// Angles are in degrees. Thigh and arm swing are positive forwards; knee and elbow are how far
        /// the joint is bent; lean tips the upper body forwards. The lower foot stays on the floor.
        /// </summary>
        public void Pose(float leftLeg, float leftBend, float rightLeg, float rightBend,
            float lean, float leftArm, float leftOut, float rightArm, float elbow)
        {
            leftThigh.localRotation = Quaternion.Euler(-leftLeg, 0f, 0f);
            leftKnee.localRotation = Quaternion.Euler(leftBend, 0f, 0f);
            rightThigh.localRotation = Quaternion.Euler(-rightLeg, 0f, 0f);
            rightKnee.localRotation = Quaternion.Euler(rightBend, 0f, 0f);
            torso.localRotation = Quaternion.Euler(lean, 0f, 0f);
            head.localRotation = Quaternion.Euler(-lean * 0.7f, 0f, 0f); // keep looking down the lane

            // Arms are given against the floor, so take the lean back out.
            leftShoulder.localRotation = Quaternion.Euler(-leftArm - lean, 0f, -leftOut);
            rightShoulder.localRotation = Quaternion.Euler(-rightArm - lean, 0f, 0f);
            leftElbow.localRotation = Quaternion.Euler(-elbow, 0f, 0f);
            rightElbow.localRotation = Quaternion.identity; // the bowling arm swings straight

            float drop = Mathf.Max(Drop(leftLeg, leftBend), Drop(rightLeg, rightBend));
            hips.localPosition = new Vector3(0f, drop + Ankle, 0f);
        }

        private static float Drop(float leg, float bend)
        {
            return Thigh * Mathf.Cos(leg * Mathf.Deg2Rad) + Shin * Mathf.Cos((bend - leg) * Mathf.Deg2Rad);
        }

        public void Build(int index)
        {
            var look = Looks[index % Looks.Length];
            var skin = Art.Mat(look.Skin, 0.3f);
            var hair = Art.Mat(look.HairColor, 0.25f);
            var shirt = Art.Mat(look.Shirt, 0.15f);
            var trousers = Art.Mat(look.Trousers, 0.1f);
            var shoe = Art.Mat(look.Shoes, 0.55f);
            var sole = Art.Mat(new Color(0.9f, 0.86f, 0.75f), 0.3f);
            float wide = look.Build;

            var body = Joint(transform, "Body", Vector3.zero);
            body.localScale = Vector3.one * look.Height;

            hips = Joint(body, "Hips", new Vector3(0f, Thigh + Shin + Ankle, 0f));
            Round(hips, "Pelvis", new Vector3(0f, 0.01f, 0f), new Vector3(0.31f * wide, 0.17f, 0.21f * wide), trousers);
            Round(hips, "Belt", new Vector3(0f, 0.08f, 0f), new Vector3(0.29f * wide, 0.05f, 0.2f * wide), shoe);

            for (int side = -1; side <= 1; side += 2)
            {
                var thigh = Joint(hips, "Thigh", new Vector3(side * 0.085f * wide, 0f, 0f));
                Limb(thigh, Thigh, 0.14f * wide, trousers);
                var knee = Joint(thigh, "Knee", new Vector3(0f, -Thigh, 0f));
                Limb(knee, Shin, 0.11f * wide, trousers);
                Round(knee, "Shoe", new Vector3(0f, -Shin - 0.025f, 0.055f), new Vector3(0.12f, 0.085f, 0.26f), shoe);
                Art.Box(knee, "Sole", new Vector3(0f, -Shin - 0.065f, 0.055f), new Vector3(0.1f, 0.018f, 0.22f), sole, false);
                if (side < 0) { leftThigh = thigh; leftKnee = knee; }
                else { rightThigh = thigh; rightKnee = knee; }
            }

            torso = Joint(hips, "Torso", new Vector3(0f, 0.07f, 0f));
            var trunk = new GameObject("Shirt");
            trunk.transform.SetParent(torso, false);
            trunk.transform.localScale = new Vector3(wide, 1f, 0.64f * wide);
            trunk.AddComponent<MeshFilter>().sharedMesh = Art.Lathe(ShirtShape, 24, 1, i => 0);
            trunk.AddComponent<MeshRenderer>().sharedMaterial = shirt;

            for (int side = -1; side <= 1; side += 2)
            {
                var shoulder = Joint(torso, "Shoulder", new Vector3(side * ShoulderWidth * wide, 0.45f, 0f));
                Art.Ball(shoulder, "Shoulder cap", Vector3.zero, 0.095f * wide, shirt);
                Limb(shoulder, UpperArm, 0.085f * wide, shirt);
                var elbow = Joint(shoulder, "Elbow", new Vector3(0f, -UpperArm, 0f));
                Limb(elbow, Forearm, 0.068f * wide, skin);
                Round(elbow, "Hand", new Vector3(0f, -Forearm - 0.045f, 0f), new Vector3(0.05f, 0.11f, 0.08f), skin);
                Round(elbow, "Thumb", new Vector3(-side * 0.012f, -Forearm - 0.035f, 0.045f), new Vector3(0.028f, 0.065f, 0.028f), skin);
                if (side < 0) { leftShoulder = shoulder; leftElbow = elbow; }
                else { rightShoulder = shoulder; rightElbow = elbow; }
            }

            var neck = Joint(torso, "Neck", new Vector3(0f, 0.53f, 0f));
            Round(neck, "Throat", new Vector3(0f, 0.035f, 0f), new Vector3(0.085f, 0.1f, 0.085f), skin);
            head = Joint(neck, "Head", new Vector3(0f, 0.07f, 0f));
            BuildHead(look, skin, hair, shirt);
            AddDetails(index % Looks.Length, look, skin, hair, shirt, trousers, shoe, sole);
            AddFacePhoto(index % Looks.Length, look.Skin,
                look.Beard ? Color.Lerp(look.Skin, look.HairColor, 0.7f) : look.Skin);

            Pose(0f, 0f, 0f, 0f, 0f, 0f, 6f, 0f, 10f);
        }

        private void BuildHead(Look look, Material skin, Material hair, Material shirt)
        {
            var white = Art.Mat(new Color(0.95f, 0.95f, 0.93f), 0.7f);
            var dark = Art.Mat(new Color(0.07f, 0.05f, 0.04f), 0.7f);
            var lips = Art.Mat(Color.Lerp(look.Skin, new Color(0.55f, 0.12f, 0.12f), 0.55f), 0.45f);

            Round(head, "Skull", new Vector3(0f, 0.09f, 0f), new Vector3(0.175f, 0.225f, 0.195f), skin);
            for (int side = -1; side <= 1; side += 2)
            {
                Round(head, "Ear", new Vector3(side * 0.087f, 0.085f, -0.005f), new Vector3(0.025f, 0.05f, 0.035f), skin);
                Round(head, "Eye", new Vector3(side * 0.034f, 0.105f, 0.09f), new Vector3(0.03f, 0.018f, 0.015f), white);
                Art.Ball(head, "Iris", new Vector3(side * 0.033f, 0.105f, 0.097f), 0.012f, dark);
                Art.Box(head, "Brow", new Vector3(side * 0.035f, 0.128f, 0.092f), new Vector3(0.038f, 0.008f, 0.012f), hair, false);
            }
            Round(head, "Nose", new Vector3(0f, 0.078f, 0.098f), new Vector3(0.028f, 0.05f, 0.035f), skin);
            Round(head, "Mouth", new Vector3(0f, 0.038f, 0.086f), new Vector3(0.05f, 0.014f, 0.014f), lips);
            if (look.Beard)
                Round(head, "Beard", new Vector3(0f, 0.01f, 0.05f), new Vector3(0.12f, 0.065f, 0.09f), hair);

            var top = look.Style == Hair.Cap ? shirt : hair;
            // Sits high and back so the face stays clear.
            Round(head, "Hair top", new Vector3(0f, 0.15f, -0.018f), new Vector3(0.19f, 0.13f, 0.2f), top);
            Round(head, "Hair back", new Vector3(0f, 0.1f, -0.04f), new Vector3(0.18f, 0.17f, 0.14f), hair);
            switch (look.Style)
            {
                case Hair.Tousled:
                    Sideburns(hair);
                    // Loose curls heaped on top, leaning a little to one side.
                    for (int row = 0; row < 3; row++)
                        for (int i = -2; i <= 2; i++)
                            Art.Ball(head, "Lock", new Vector3(i * 0.031f + row * 0.006f,
                                0.19f + (row == 1 ? 0.016f : 0f) - Mathf.Abs(i) * 0.008f, 0.045f - row * 0.045f),
                                0.046f + (i + row & 1) * 0.008f, hair);
                    break;
                case Hair.Swept:
                    Sideburns(hair);
                    var quiff = Round(head, "Quiff", new Vector3(0.012f, 0.19f, 0.018f), new Vector3(0.15f, 0.065f, 0.15f), hair);
                    quiff.localRotation = Quaternion.Euler(-10f, 0f, -9f);
                    break;
                case Hair.Long:
                    Round(head, "Hair fall", new Vector3(0f, 0f, -0.065f), new Vector3(0.2f, 0.29f, 0.09f), hair);
                    for (int side = -1; side <= 1; side += 2)
                        for (int i = 0; i < 4; i++)
                            Round(head, "Wave", new Vector3(side * (0.088f + (i & 1) * 0.012f), 0.13f - i * 0.045f, -0.02f),
                                new Vector3(0.05f, 0.085f, 0.075f), hair);
                    break;
                case Hair.Curly:
                    // A chin-length mass of curls round the sides, back and crown, clear of the face.
                    for (int ring = 0; ring < 4; ring++)
                        for (int i = 0; i < 16; i++)
                        {
                            float angle = (65f + i * 15.3f + (ring % 2) * 7f) * Mathf.Deg2Rad;
                            Art.Ball(head, "Curl", new Vector3(Mathf.Sin(angle) * 0.095f, 0.16f - ring * 0.04f,
                                Mathf.Cos(angle) * 0.095f - 0.015f), 0.048f, hair);
                        }
                    for (int i = -2; i <= 2; i++)
                        Art.Ball(head, "Curl", new Vector3(i * 0.034f, 0.2f - Mathf.Abs(i) * 0.012f, 0.035f), 0.048f, hair);
                    break;
                case Hair.Bun:
                    Art.Ball(head, "Bun", new Vector3(0f, 0.222f, -0.05f), 0.095f, hair);
                    Sideburns(hair);
                    for (int side = -1; side <= 1; side += 2)
                        Round(head, "Strand", new Vector3(side * 0.082f, 0.075f, 0.042f), new Vector3(0.012f, 0.13f, 0.016f), hair)
                            .localRotation = Quaternion.Euler(0f, 0f, -side * 5f);
                    break;
                case Hair.Cap:
                    Sideburns(hair);
                    Round(head, "Peak", new Vector3(0f, 0.172f, 0.075f), new Vector3(0.135f, 0.016f, 0.1f), top);
                    break;
            }
        }

        private void Sideburns(Material hair)
        {
            for (int side = -1; side <= 1; side += 2)
                Round(head, "Sideburn", new Vector3(side * 0.081f, 0.13f, 0.002f), new Vector3(0.026f, 0.085f, 0.085f), hair);
        }

        private static Transform Joint(Transform parent, string name, Vector3 position)
        {
            var joint = new GameObject(name).transform;
            joint.SetParent(parent, false);
            joint.localPosition = position;
            return joint;
        }

        /// <summary>An ellipsoid of the given size.</summary>
        private static Transform Round(Transform parent, string name, Vector3 position, Vector3 size, Material material)
        {
            var part = Art.Ball(parent, name, position, 1f, material).transform;
            part.localScale = size;
            return part;
        }

        /// <summary>A rounded limb hanging from its joint.</summary>
        private static void Limb(Transform joint, float length, float thickness, Material material)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            go.name = "Limb";
            Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(joint, false);
            go.transform.localPosition = new Vector3(0f, -length / 2f, 0f);
            go.transform.localScale = new Vector3(thickness, (length + thickness * 0.6f) / 2f, thickness);
            go.GetComponent<MeshRenderer>().sharedMaterial = material;
        }

        private static Color Rgb(int r, int g, int b) => new Color(r / 255f, g / 255f, b / 255f);

        private static Look New(Color skin, Color hair, Color shirt, Color trousers, Color shoes,
            Hair style, float height, float build, bool beard, Color trim)
        {
            return new Look
            {
                Skin = skin, HairColor = hair, Shirt = shirt, Trousers = trousers, Shoes = shoes,
                Style = style, Height = height, Build = build, Beard = beard, Trim = trim
            };
        }
    }
}
