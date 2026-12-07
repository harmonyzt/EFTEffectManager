using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace EFTEffectManager
{
    internal static class BlurRenderer
    {
        private const int LevelCount = 4;
        private const int BaseDivisor = 4;

        // Magically copy the trick EFTs FastBlur uses >:)
        private static readonly int[] LevelIterations = { 1, 2, 4, 8 };

        private static readonly RenderTexture[] Levels = new RenderTexture[LevelCount];

        private static readonly int MainTexId = Shader.PropertyToID("_MainTex");

        private static Material _material;
        private static bool _failed;
        
        internal static void Render(RenderTexture image, List<BlurInstance> blurs)
        {
            if (_failed || image == null || !AnyVisible(blurs))
            {
                return;
            }

            RenderTexture previous = RenderTexture.active;
            bool previousSrgbWrite = GL.sRGBWrite;

            try
            {
                CreateLevels(image);
                DrawBlurs(image, blurs);
            }
            catch (Exception e)
            {
                // Losing the blur is fine so we toss it out and disable blur
                // I usually don't do it this way, since this would complicate things even more with debugging, but losing a frame is more crucial than blur itself.
                _failed = true;
                EffectsManager.Log.LogError($"EFTEffectManager: blur rendering failed and was disabled: {e}");
            }
            finally
            {
                ReleaseLevels();
                RenderTexture.active = previous;
                GL.sRGBWrite = previousSrgbWrite;
            }
        }

        private static bool AnyVisible(List<BlurInstance> blurs)
        {
            foreach (BlurInstance blur in blurs)
            {
                if (blur.IsVisible)
                {
                    return true;
                }
            }

            return false;
        }

        private static void CreateLevels(RenderTexture image)
        {
            int width = Mathf.Max(1, image.width / BaseDivisor);
            int height = Mathf.Max(1, image.height / BaseDivisor);

            RenderTexture work = GetTexture(width, height);
            RenderTexture scratch = GetTexture(Mathf.Max(1, width / 2), Mathf.Max(1, height / 2));

            try
            {
                Graphics.Blit(image, work);

                int iteration = 0;
                for (int level = 0; level < LevelCount; level++)
                {
                    while (iteration < LevelIterations[level])
                    {
                        Graphics.Blit(work, scratch);
                        Graphics.Blit(scratch, work);
                        
                        iteration++;
                    }

                    Levels[level] = GetTexture(width, height);
                    Graphics.Blit(work, Levels[level]);
                }
            }
            finally
            {
                RenderTexture.ReleaseTemporary(work);
                RenderTexture.ReleaseTemporary(scratch);
            }
        }

        private static void DrawBlurs(RenderTexture image, List<BlurInstance> blurs)
        {
            if (_material == null)
            {
                _material = new Material(Graphic.defaultGraphicMaterial)
                {
                    hideFlags = HideFlags.HideAndDontSave
                };
            }

            Graphics.SetRenderTarget(image);
            GL.sRGBWrite = image.sRGB;

            GL.PushMatrix();
            try
            {
                // Draw in screen space
                // Note to myself: Never use Graphics.DrawMeshNow, which would use the camera's perspective
                GL.LoadOrtho();
                GL.modelview = Matrix4x4.identity;
                GL.Viewport(new Rect(0f, 0f, image.width, image.height));

                foreach (BlurInstance blur in blurs)
                {
                    if (!blur.IsVisible)
                    {
                        continue;
                    }

                    int level = Mathf.RoundToInt(blur.BlurSize * (LevelCount - 1));
                    _material.SetTexture(MainTexId, Levels[level]);

                    if (_material.SetPass(0))
                    {
                        DrawVertices(blur);
                    }
                }
            }
            finally
            {
                GL.PopMatrix();
            }
        }
        
        // Emits the blurs masked quad
        private static void DrawVertices(BlurInstance blur)
        {
            Vector3[] vertices = blur.Vertices;
            Vector2[] uv = blur.Uv;
            Color[] mask = blur.Colors;
            int[] triangles = blur.Triangles;

            Color tint = blur.Color;
            tint.a *= blur.Alpha;

            GL.Begin(GL.TRIANGLES);
            for (int i = 0; i < triangles.Length; i++)
            {
                int index = triangles[i];
                Color color = mask[index];
                color.r *= tint.r;
                color.g *= tint.g;
                color.b *= tint.b;
                color.a *= tint.a;

                GL.Color(color);
                GL.TexCoord(uv[index]);
                GL.Vertex(vertices[index]);
            }
            
            GL.End();
        }

        private static RenderTexture GetTexture(int width, int height)
        {
            // whatever the camera left in there would punch holes in the blur so we don't need alpha 
            RenderTexture texture = RenderTexture.GetTemporary(width, height, 0, RenderTextureFormat.RGB111110Float);
            texture.filterMode = FilterMode.Bilinear;
            texture.wrapMode = TextureWrapMode.Clamp;
            
            return texture;
        }

        private static void ReleaseLevels()
        {
            for (int i = 0; i < Levels.Length; i++)
            {
                if (Levels[i] != null)
                {
                    RenderTexture.ReleaseTemporary(Levels[i]);
                    Levels[i] = null;
                }
            }
        }
    }

    // Build the fullscreen grid, since we rawdogging shaders here.
    internal static class BlurMesh
    {
        private const int Cells = 32;
        private const int Side = Cells + 1;

        internal static Mesh Create(out Vector3[] vertices, out Vector2[] uvs, out int[] triangles)
        {
            vertices = new Vector3[Side * Side];
            uvs = new Vector2[vertices.Length];
            triangles = new int[Cells * Cells * 6];
            int triangle = 0;

            for (int y = 0; y < Side; y++)
            {
                for (int x = 0; x < Side; x++)
                {
                    int index = y * Side + x;
                    uvs[index] = new Vector2(x / (float)Cells, y / (float)Cells);
                    vertices[index] = uvs[index];

                    if (x == Cells || y == Cells)
                    {
                        continue;
                    }

                    triangles[triangle++] = index;
                    triangles[triangle++] = index + Side;
                    triangles[triangle++] = index + Side + 1;
                    triangles[triangle++] = index + Side + 1;
                    triangles[triangle++] = index + 1;
                    triangles[triangle++] = index;
                }
            }

            var mesh = new Mesh
            {
                name = "EFTEffectManager_Blur",
                hideFlags = HideFlags.HideAndDontSave,
                vertices = vertices,
                uv = uvs,
                triangles = triangles
            };

            mesh.MarkDynamic();
            return mesh;
        }

        /// <summary>Same blur everywhere.</summary>
        internal static void SetFullScreen(Color[] colors)
        {
            for (int i = 0; i < colors.Length; i++)
            {
                colors[i] = Color.white;
            }
        }

        /// <summary>Clear center, blurred edges.</summary>
        internal static void SetEdges(Color[] colors, float range)
        {
            float inner = Mathf.Lerp(0.95f, 0.05f, range);
            float outer = Mathf.Lerp(0.95f, 1f, range);

            // Range 0 would otherwise make both radii equal.
            outer = Mathf.Max(outer, inner + 0.01f);

            for (int y = 0; y < Side; y++)
            {
                for (int x = 0; x < Side; x++)
                {
                    float offsetX = x / (float)Cells * 2f - 1f;
                    float offsetY = y / (float)Cells * 2f - 1f;
                    float radius = Mathf.Sqrt(offsetX * offsetX + offsetY * offsetY) / 1.41421356f;

                    float mask = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(inner, outer, radius));
                    colors[y * Side + x] = new Color(1f, 1f, 1f, mask);
                }
            }
        }
    }
}
