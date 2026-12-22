using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Networking;

namespace SuperBowling
{
    /// <summary>
    /// The eye and mouth points below belong to the current pictures, so update them when one changes.
    /// Puts a picture on a bowler's face when StreamingAssets/Faces holds one named after them
    /// (John.png, Joan.jpg and so on). Use a square, front-facing head shot. Without a picture
    /// the modelled face stays.
    /// </summary>
    public partial class BowlerFigure
    {
        private static readonly string[] FaceFiles = { "John", "Joan", "Alex", "Wendy", "Fred", "Alice" };

        // Where the eyes (left then right, as you look at the picture) and the middle of the mouth
        // are in each picture: x and y as fractions from the top left corner.
        private static readonly Vector2[][] Landmarks =
        {
            Marks(502, 507, 201, 178, 292, 164, 256, 253),
            Marks(501, 505, 207, 173, 299, 151, 272, 246),
            Marks(508, 508, 227, 160, 318, 171, 265, 255),
            Marks(504, 505, 232, 158, 325, 183, 260, 262),
            Marks(506, 505, 231, 142, 328, 155, 268, 247),
            Marks(509, 509, 241, 187, 331, 201, 273, 283)
        };

        private static Vector2[] Marks(float width, float height, float leftX, float leftY,
            float rightX, float rightY, float mouthX, float mouthY)
        {
            return new[]
            {
                new Vector2(leftX / width, leftY / height), new Vector2(rightX / width, rightY / height),
                new Vector2(mouthX / width, mouthY / height)
            };
        }

        // Modelled features that a picture replaces.
        private static readonly HashSet<string> Features = new HashSet<string>
        {
            "Eye", "Iris", "Glint", "Eyelid", "Brow", "Nose", "Nose tip", "Nostril", "Mouth", "Upper lip",
            "Beard", "Moustache", "Chin", "Frame top", "Frame bottom", "Frame side", "Temple", "Bridge", "Fringe"
        };

        private void AddFacePhoto(int index, Color skin, Color chin)
        {
            var photo = LoadFace(FaceFiles[index]);
            if (photo == null) return;

            foreach (Transform part in head)
                if (Features.Contains(part.name)) part.gameObject.SetActive(false);

            var go = new GameObject("Face picture");
            go.transform.SetParent(head, false);
            go.AddComponent<MeshFilter>().sharedMesh = FaceMesh();
            var material = Art.Mat(Color.white, 0.2f);
            material.mainTexture = Blend(photo, skin, chin, Landmarks[index]);
            go.AddComponent<MeshRenderer>().sharedMaterial = material;
        }

        private static Texture2D LoadFace(string name)
        {
            foreach (var extension in new[] { ".png", ".jpg", ".jpeg" })
            {
                var path = Path.Combine(Application.streamingAssetsPath, "Faces", name + extension);
                var bytes = ReadStreamingFile(path);
                if (bytes == null) continue;
                var texture = new Texture2D(2, 2);
                if (texture.LoadImage(bytes)) return texture;
                Debug.LogWarning("Could not read face picture " + path);
            }
            return null;
        }

        private static byte[] ReadStreamingFile(string path)
        {
            if (!path.Contains("://")) return File.Exists(path) ? File.ReadAllBytes(path) : null;

            // On Android the file is packed inside the app, and only a web request can open it.
            using (var request = UnityWebRequest.Get(path))
            {
                var operation = request.SendWebRequest();
                while (!operation.isDone) { }
                return request.result == UnityWebRequest.Result.Success ? request.downloadHandler.data : null;
            }
        }

        // The patch of the skull that carries the picture, and where the picture sits on it.
        private const float FaceHalfWidth = 0.074f;
        private const float FaceHalfHeight = 0.098f;
        private const float FaceCentre = 0.08f;

        /// <summary>
        /// The point of the picture that belongs at (x, y) on the head, chosen so the picture's eyes and
        /// mouth land where the modelled ones are. This also straightens a tilted head.
        /// </summary>
        private static Vector2 PhotoUv(float x, float y, Vector2[] marks)
        {
            const float eyeX = 0.034f, eyeY = 0.105f, mouthY = 0.04f;
            var left = new Vector2(marks[0].x, 1f - marks[0].y);
            var right = new Vector2(marks[1].x, 1f - marks[1].y);
            var mouth = new Vector2(marks[2].x, 1f - marks[2].y);
            var eyes = (left + right) / 2f;
            // The head faces +z, so the viewer's left is its +x.
            return eyes + (left - right) * (x / (2f * eyeX)) + (eyes - mouth) * ((y - eyeY) / (eyeY - mouthY));
        }

        /// <summary>Lays the picture out over the face patch and fades its edge into the skin colour.</summary>
        private static Texture2D Blend(Texture2D photo, Color skin, Color chin, Vector2[] marks)
        {
            const int size = 512;
            var result = new Texture2D(size, size, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color[size * size];
            for (int py = 0; py < size; py++)
                for (int px = 0; px < size; px++)
                {
                    // -1 to 1 across the patch, running the same way as the picture.
                    float s = (px + 0.5f) / size * 2f - 1f, t = (py + 0.5f) / size * 2f - 1f;
                    var uv = PhotoUv(-s * FaceHalfWidth, FaceCentre + t * FaceHalfHeight, marks);
                    float edge = new Vector2(s, t).magnitude;
                    var rim = Color.Lerp(skin, chin, Mathf.InverseLerp(-0.4f, -0.7f, t));
                    pixels[py * size + px] = Color.Lerp(photo.GetPixelBilinear(uv.x, uv.y), rim,
                        Mathf.InverseLerp(0.84f, 1f, edge));
                }
            result.SetPixels(pixels);
            result.Apply(true);
            Destroy(photo);
            return result;
        }

        private static Mesh FaceMesh()
        {
            const int rings = 10, around = 32;
            var vertices = new List<Vector3>();
            var uvs = new List<Vector2>();
            var triangles = new List<int>();

            for (int r = 0; r <= rings; r++)
                for (int a = 0; a <= around; a++)
                {
                    float angle = a * Mathf.PI * 2f / around;
                    float x = Mathf.Cos(angle) * FaceHalfWidth * r / rings;
                    float y = FaceCentre + Mathf.Sin(angle) * FaceHalfHeight * r / rings;
                    // Just proud of the skull ellipsoid.
                    float inside = 1f - Mathf.Pow(x / 0.0875f, 2f) - Mathf.Pow((y - 0.09f) / 0.1125f, 2f);
                    float z = 0.0975f * Mathf.Sqrt(Mathf.Max(0f, inside)) + 0.002f;
                    vertices.Add(new Vector3(x, y, z));
                    uvs.Add(new Vector2(0.5f - x / (2f * FaceHalfWidth), 0.5f + (y - FaceCentre) / (2f * FaceHalfHeight)));
                }

            void Face(int a, int b, int c)
            {
                // Wind every triangle to face forwards.
                if (Vector3.Cross(vertices[b] - vertices[a], vertices[c] - vertices[a]).z < 0f) (b, c) = (c, b);
                triangles.Add(a); triangles.Add(b); triangles.Add(c);
            }

            for (int r = 0; r < rings; r++)
                for (int a = 0; a < around; a++)
                {
                    int i = r * (around + 1) + a, j = i + around + 1;
                    if (r > 0) Face(i, j, i + 1);
                    Face(i + 1, j, j + 1);
                }

            var mesh = new Mesh { name = "Face" };
            mesh.SetVertices(vertices);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}