using UnityEngine;
using UnityEngine.Rendering;

namespace SuperBowling
{
    /// <summary>The finishing touches on a bowler: fingers, face, clothing trim and shoes.</summary>
    public partial class BowlerFigure
    {
        private void AddDetails(int index, Look look, Material skin, Material hair, Material shirt,
            Material trousers, Material shoe, Material sole)
        {
            var trim = Art.Mat(look.Trim, 0.2f);
            var seam = Art.Mat(look.Trousers * 0.6f, 0.1f);
            var black = Art.Mat(new Color(0.04f, 0.04f, 0.05f), 0.5f);
            var metal = Art.Mat(new Color(0.8f, 0.72f, 0.45f), 0.75f, 0.8f);

            ShirtDetails(look, shirt, trim);
            TrouserDetails(look.Build, trousers, seam, black, metal);
            LegDetails(leftKnee, look.Build, trousers, seam, trim, sole, black);
            LegDetails(rightKnee, look.Build, trousers, seam, trim, sole, black);
            ArmDetails(leftShoulder, leftElbow, -1, look.Build, skin, trim, black, metal);
            ArmDetails(rightShoulder, rightElbow, 1, look.Build, skin, trim, black, metal);
            FaceDetails(index, look, skin, hair, trim, black, metal);

            // Tiny parts do not need to cast shadows.
            foreach (var part in GetComponentsInChildren<MeshRenderer>())
                if (part.bounds.size.magnitude < 0.09f) part.shadowCastingMode = ShadowCastingMode.Off;
        }

        /// <summary>How far the front or back of the shirt is from the spine at a height.</summary>
        private static float ChestDepth(float y, float build)
        {
            float radius = ShirtShape[ShirtShape.Length - 1].x;
            for (int i = 1; i < ShirtShape.Length; i++)
                if (y <= ShirtShape[i].y)
                {
                    radius = Mathf.Lerp(ShirtShape[i - 1].x, ShirtShape[i].x,
                        Mathf.InverseLerp(ShirtShape[i - 1].y, ShirtShape[i].y, y));
                    break;
                }
            return radius * 0.64f * build;
        }

        private void ShirtDetails(Look look, Material shirt, Material trim)
        {
            float wide = look.Build;
            Band(0.29f, 0.35f, wide, trim);
            Band(0.365f, 0.38f, wide, trim);
            Band(0f, 0.025f, wide, trim);

            // Button placket down the front.
            var button = Art.Mat(new Color(0.93f, 0.92f, 0.86f), 0.7f);
            for (float y = 0.07f; y < 0.5f; y += 0.075f)
                Art.Ball(torso, "Button", new Vector3(0f, y, ChestDepth(y, wide) + 0.004f), 0.017f, button);

            for (int side = -1; side <= 1; side += 2)
            {
                var collar = Art.Box(torso, "Collar", new Vector3(side * 0.043f, 0.535f, 0.052f),
                    new Vector3(0.075f, 0.014f, 0.05f), trim, false).transform;
                collar.localRotation = Quaternion.Euler(28f, side * 25f, -side * 18f);
            }

            // Chest badge and a club emblem on the back.
            Round(torso, "Badge", new Vector3(0.075f * wide, 0.43f, ChestDepth(0.43f, wide) * 0.9f),
                new Vector3(0.045f, 0.045f, 0.014f), trim);
            float back = -ChestDepth(0.43f, wide) - 0.002f;
            Round(torso, "Emblem", new Vector3(0f, 0.43f, back), new Vector3(0.11f, 0.11f, 0.012f), trim);
            Round(torso, "Emblem ball", new Vector3(0f, 0.43f, back - 0.006f), new Vector3(0.06f, 0.06f, 0.01f), shirt);
        }

        private void Band(float bottom, float top, float build, Material material)
        {
            float middle = (bottom + top) / 2f;
            Vector2[] shape =
            {
                new Vector2(ChestDepth(bottom, 1f) / 0.64f + 0.003f, bottom),
                new Vector2(ChestDepth(middle, 1f) / 0.64f + 0.003f, middle),
                new Vector2(ChestDepth(top, 1f) / 0.64f + 0.003f, top)
            };
            var band = new GameObject("Stripe");
            band.transform.SetParent(torso, false);
            band.transform.localScale = new Vector3(build, 1f, 0.64f * build);
            band.AddComponent<MeshFilter>().sharedMesh = Art.Lathe(shape, 20, 1, i => 0);
            band.AddComponent<MeshRenderer>().sharedMaterial = material;
        }

        private void TrouserDetails(float wide, Material trousers, Material seam, Material black, Material metal)
        {
            Art.Box(hips, "Buckle", new Vector3(0f, 0.08f, 0.101f * wide), new Vector3(0.055f, 0.038f, 0.012f), metal, false);
            Art.Box(hips, "Buckle hole", new Vector3(0f, 0.08f, 0.108f * wide), new Vector3(0.03f, 0.018f, 0.004f), black, false);
            for (int side = -1; side <= 1; side += 2)
            {
                Art.Box(hips, "Back pocket", new Vector3(side * 0.062f * wide, -0.005f, -0.1f * wide),
                    new Vector3(0.07f, 0.075f, 0.012f), seam, false);
                Art.Box(hips, "Belt loop", new Vector3(side * 0.075f * wide, 0.08f, 0.095f * wide),
                    new Vector3(0.016f, 0.062f, 0.012f), trousers, false);
            }
        }

        private static void LegDetails(Transform knee, float wide, Material trousers, Material seam,
            Material trim, Material sole, Material black)
        {
            Art.Ball(knee, "Knee cap", Vector3.zero, 0.115f * wide, trousers);
            Round(knee, "Cuff", new Vector3(0f, -Shin + 0.035f, 0f), new Vector3(0.12f * wide, 0.038f, 0.12f * wide), seam);
            Round(knee, "Sock", new Vector3(0f, -Shin + 0.008f, 0f), new Vector3(0.09f, 0.05f, 0.09f), sole);
            Round(knee, "Toe cap", new Vector3(0f, -Shin - 0.033f, 0.142f), new Vector3(0.11f, 0.068f, 0.095f), trim);
            Round(knee, "Heel", new Vector3(0f, -Shin - 0.028f, -0.043f), new Vector3(0.11f, 0.075f, 0.075f), trim);
            for (int i = 0; i < 3; i++)
                Art.Box(knee, "Lace", new Vector3(0f, -Shin + 0.017f - i * 0.004f, 0.062f + i * 0.024f),
                    new Vector3(0.058f, 0.007f, 0.009f), black, false);
        }

        private static void ArmDetails(Transform shoulder, Transform elbow, int side, float wide,
            Material skin, Material trim, Material black, Material metal)
        {
            Round(shoulder, "Sleeve cuff", new Vector3(0f, -UpperArm + 0.025f, 0f),
                new Vector3(0.096f * wide, 0.034f, 0.096f * wide), trim);
            Art.Ball(elbow, "Elbow joint", Vector3.zero, 0.07f * wide, skin);

            for (int i = 0; i < 4; i++)
            {
                float z = (i - 1.5f) * 0.019f;
                float length = i == 0 ? 0.048f : i == 3 ? 0.055f : 0.064f;
                Round(elbow, "Finger", new Vector3(0f, -Forearm - 0.088f - length * 0.3f, z),
                    new Vector3(0.019f, length, 0.018f), skin);
            }

            var wrist = new Vector3(0f, -Forearm + 0.012f, 0f);
            if (side > 0)
            {
                // Wrist support on the bowling hand.
                Round(elbow, "Wrist brace", wrist, new Vector3(0.082f * wide, 0.075f, 0.082f * wide), black);
                Art.Box(elbow, "Brace strap", wrist, new Vector3(0.086f * wide, 0.016f, 0.05f), trim, false);
            }
            else
            {
                Round(elbow, "Watch strap", wrist, new Vector3(0.074f * wide, 0.026f, 0.074f * wide), black);
                Round(elbow, "Watch face", wrist + Vector3.left * (0.037f * wide), new Vector3(0.012f, 0.036f, 0.036f), metal);
            }
        }

        private void FaceDetails(int index, Look look, Material skin, Material hair, Material trim,
            Material black, Material metal)
        {
            var glint = Art.Glow(Color.white, 0.8f);
            var lip = Art.Mat(Color.Lerp(look.Skin, new Color(0.6f, 0.15f, 0.15f), 0.45f), 0.55f);

            Round(head, "Upper lip", new Vector3(0f, 0.047f, 0.087f), new Vector3(0.044f, 0.009f, 0.013f), lip);
            Round(head, "Chin", new Vector3(0f, 0.008f, 0.052f), new Vector3(0.075f, 0.045f, 0.06f), look.Beard ? hair : skin);
            Round(head, "Nose tip", new Vector3(0f, 0.064f, 0.108f), new Vector3(0.028f, 0.022f, 0.022f), skin);
            for (int side = -1; side <= 1; side += 2)
            {
                Round(head, "Nostril", new Vector3(side * 0.012f, 0.062f, 0.103f), new Vector3(0.016f, 0.014f, 0.016f), skin);
                Art.Ball(head, "Glint", new Vector3(side * 0.031f, 0.108f, 0.1025f), 0.0035f, glint);
                Art.Box(head, "Eyelid", new Vector3(side * 0.034f, 0.1155f, 0.0945f), new Vector3(0.032f, 0.005f, 0.008f), skin, false);
                Round(head, "Inner ear", new Vector3(side * 0.098f, 0.085f, -0.003f), new Vector3(0.006f, 0.026f, 0.018f), lip);
            }
            if (look.Beard)
                Round(head, "Moustache", new Vector3(0f, 0.054f, 0.092f), new Vector3(0.058f, 0.014f, 0.016f), hair);

            // A few locks to break up the smooth hair shape.
            if (look.Style == Hair.Swept || look.Style == Hair.Long)
                for (int i = -2; i <= 2; i++)
                {
                    var lock_ = Round(head, "Fringe", new Vector3(i * 0.031f, 0.184f - Mathf.Abs(i) * 0.008f, 0.058f - Mathf.Abs(i) * 0.008f),
                        new Vector3(0.045f, 0.028f, 0.05f), hair);
                    lock_.localRotation = Quaternion.Euler(18f, i * 14f, -i * 9f);
                }
            if (look.Style == Hair.Cap)
                Art.Ball(head, "Cap button", new Vector3(0f, 0.218f, -0.018f), 0.024f, trim);
            if (index == 1 || index == 3) // Joan and Wendy wear hoops
                for (int side = -1; side <= 1; side += 2)
                    Art.Ball(head, "Earring", new Vector3(side * 0.1f, 0.05f, 0.012f), 0.019f, metal);
            if (index == 4) Glasses(black); // Fred
        }

        private void Glasses(Material frame)
        {
            const float z = 0.111f, y = 0.105f;
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * 0.036f;
                Art.Box(head, "Frame top", new Vector3(x, y + 0.018f, z), new Vector3(0.052f, 0.006f, 0.005f), frame, false);
                Art.Box(head, "Frame bottom", new Vector3(x, y - 0.018f, z), new Vector3(0.052f, 0.004f, 0.005f), frame, false);
                for (int edge = -1; edge <= 1; edge += 2)
                    Art.Box(head, "Frame side", new Vector3(x + edge * 0.025f, y, z), new Vector3(0.004f, 0.038f, 0.005f), frame, false);
                Art.Box(head, "Temple", new Vector3(side * 0.076f, y + 0.012f, 0.066f), new Vector3(0.004f, 0.005f, 0.095f), frame, false)
                    .transform.localRotation = Quaternion.Euler(0f, -side * 16f, 0f);
            }
            Art.Box(head, "Bridge", new Vector3(0f, y + 0.008f, z), new Vector3(0.022f, 0.005f, 0.005f), frame, false);
        }
    }
}
