using System.Collections.Generic;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace HeroTower.ToolEditor.Vfx
{
    public static class VfxParityRenderer
    {
        public static Mesh CreateTestQuad()
        {
            var mesh = new Mesh { name = "VfxParityQuad" };
            mesh.SetVertices(new List<Vector3>
            {
                new Vector3(-0.5f, -0.5f, 0), new Vector3(0.5f, -0.5f, 0),
                new Vector3(-0.5f, 0.5f, 0), new Vector3(0.5f, 0.5f, 0)
            });
            mesh.SetUVs(0, new List<Vector4>
            {
                new Vector4(0, 0, 0.7f, 0.35f), new Vector4(1, 0, 0.7f, 0.35f),
                new Vector4(0, 1, 0.7f, 0.35f), new Vector4(1, 1, 0.7f, 0.35f)
            });
            var uv1 = new Vector4(1.3f, 0, 0.15f, 0.4f);
            mesh.SetUVs(1, new List<Vector4> { uv1, uv1, uv1, uv1 });
            var color = new Color(1f, 0.8f, 0.6f, 0.9f);
            mesh.SetColors(new List<Color> { color, color, color, color });
            mesh.SetTriangles(new[] { 0, 2, 1, 1, 2, 3 }, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        // Vẽ hai material trong cùng một lần render để _Time giống hệt nhau.
        public static (Texture2D left, Texture2D right) RenderPair(Material left, Material right, Mesh quad, int size = 256)
        {
            // Lần render đầu sau import có thể dùng shader placeholder (biên dịch async) hoặc texture chưa nạp đủ:
            // tắt async và vẽ khởi động một lần rồi bỏ.
            bool async = UnityEditor.ShaderUtil.allowAsyncCompilation;
            UnityEditor.ShaderUtil.allowAsyncCompilation = false;
            Texture2D full;
            try
            {
                Object.DestroyImmediate(Render(new[] { left, right }, quad, size));
                full = Render(new[] { left, right }, quad, size);
            }
            finally { UnityEditor.ShaderUtil.allowAsyncCompilation = async; }

            var a = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var b = new Texture2D(size, size, TextureFormat.RGBA32, false);
            a.SetPixels32(Crop(full, 0, size));
            b.SetPixels32(Crop(full, size, size));
            a.Apply();
            b.Apply();
            Object.DestroyImmediate(full);
            return (a, b);
        }

        static Color32[] Crop(Texture2D source, int x, int size)
        {
            var all = source.GetPixels32();
            var result = new Color32[size * size];
            for (int row = 0; row < size; row++)
                System.Array.Copy(all, row * source.width + x, result, row * size, size);
            return result;
        }

        static Texture2D Render(Material[] materials, Mesh quad, int size)
        {
            int width = size * materials.Length;
            var scene = EditorSceneManager.NewPreviewScene();
            var descriptor = new RenderTextureDescriptor(width, size, RenderTextureFormat.ARGB32, 24)
            {
                sRGB = QualitySettings.activeColorSpace == ColorSpace.Linear
            };
            var rt = RenderTexture.GetTemporary(descriptor);

            var cameraGo = new GameObject("VfxParityCamera");
            SceneManager.MoveGameObjectToScene(cameraGo, scene);
            cameraGo.transform.position = new Vector3(0, 0, -1);
            var camera = cameraGo.AddComponent<UnityEngine.Camera>();
            camera.scene = scene;
            camera.enabled = false;
            camera.orthographic = true;
            camera.orthographicSize = 0.5f;
            camera.nearClipPlane = 0.01f;
            camera.farClipPlane = 10f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Color.clear;
            camera.allowHDR = false;
            camera.allowMSAA = false;
            camera.targetTexture = rt;

            for (int i = 0; i < materials.Length; i++)
            {
                var quadGo = new GameObject("VfxParityQuad");
                SceneManager.MoveGameObjectToScene(quadGo, scene);
                quadGo.transform.position = new Vector3(i - (materials.Length - 1) * 0.5f, 0, 0);
                quadGo.AddComponent<MeshFilter>().sharedMesh = quad;
                quadGo.AddComponent<MeshRenderer>().sharedMaterial = materials[i];
            }

            var request = new RenderPipeline.StandardRequest { destination = rt };
            if (RenderPipeline.SupportsRenderRequest(camera, request))
                RenderPipeline.SubmitRenderRequest(camera, request);
            else
                camera.Render();

            var previous = RenderTexture.active;
            RenderTexture.active = rt;
            var result = new Texture2D(width, size, TextureFormat.RGBA32, false);
            result.ReadPixels(new Rect(0, 0, width, size), 0, 0);
            result.Apply();
            RenderTexture.active = previous;

            camera.targetTexture = null;
            RenderTexture.ReleaseTemporary(rt);
            EditorSceneManager.ClosePreviewScene(scene);
            return result;
        }

        public static float MaxChannelDiff(Texture2D a, Texture2D b)
        {
            var pa = a.GetPixels32();
            var pb = b.GetPixels32();
            int max = 0;
            for (int i = 0; i < pa.Length; i++)
            {
                max = Mathf.Max(max, Mathf.Abs(pa[i].r - pb[i].r), Mathf.Abs(pa[i].g - pb[i].g));
                max = Mathf.Max(max, Mathf.Abs(pa[i].b - pb[i].b), Mathf.Abs(pa[i].a - pb[i].a));
            }
            return max / 255f;
        }

        public static float FractionOver(Texture2D a, Texture2D b, float tolerance)
        {
            var pa = a.GetPixels32();
            var pb = b.GetPixels32();
            int limit = Mathf.RoundToInt(tolerance * 255f);
            int over = 0;
            for (int i = 0; i < pa.Length; i++)
            {
                int d = Mathf.Max(Mathf.Abs(pa[i].r - pb[i].r), Mathf.Abs(pa[i].g - pb[i].g));
                d = Mathf.Max(d, Mathf.Abs(pa[i].b - pb[i].b), Mathf.Abs(pa[i].a - pb[i].a));
                if (d > limit) over++;
            }
            return (float)over / pa.Length;
        }

        public static float MaxChannel(Texture2D texture)
        {
            int max = 0;
            foreach (var p in texture.GetPixels32())
                max = Mathf.Max(max, p.r, Mathf.Max(p.g, p.b));
            return max / 255f;
        }

        public static Material CreateMigratedCopy(Material source)
        {
            var copy = new Material(source);
            var plan = VfxMaterialMigrator.PlanFor(source);
            if (plan != null) VfxMaterialMigrator.Apply(copy, plan);
            return copy;
        }
    }
}
