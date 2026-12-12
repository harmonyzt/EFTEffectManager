using System;
using System.Collections.Generic;
using Il2CppInterop.Runtime.Attributes;
using Il2CppInterop.Runtime.Injection;
using RenderStackStructure.Core;
using UnityEngine;
using UnityEngine.UI;

namespace EFTEffectManager
{
    internal sealed class RenderStackBlur : Il2CppSystem.Object, IImageEffect
    {
        private const int BaseDivisor = 4;
        private static readonly int[] LevelIterations = { 1, 2, 4, 8 };
        private static readonly int MainTexId = Shader.PropertyToID("_MainTex");
        private static readonly int ColorId = Shader.PropertyToID("_Color");

        private readonly RenderTexture[] _levels = new RenderTexture[LevelIterations.Length];
        private Material _material;
        private MaterialPropertyBlock _properties;
        private RenderTexture _work;
        private RenderTexture _scratch;
        private bool _enabled = true;
        private bool _failed;
        private bool _reportedDraw;

        public RenderStackBlur(IntPtr pointer) : base(pointer)
        {
        }

        public RenderStackBlur() : base(ClassInjector.DerivedConstructorPointer<RenderStackBlur>())
        {
            ClassInjector.DerivedConstructorBody(this);
        }

        public bool IsEnabled
        {
            get => _enabled && !_failed && BlurInstance.AnyVisible;
            set => _enabled = value;
        }

        public RenderResult Render(ImageEffectContext context)
        {
            if (!IsEnabled || context == null || context.Source == null || context.Destination == null)
            {
                return RenderResult.Skip;
            }

            try
            {
                QueueBlur(context, BlurInstance.ActiveBlurs);
                if (!_reportedDraw)
                {
                    _reportedDraw = true;
                    EffectsManager.Log.LogInfo($"EFTEffectManager: queued RenderStack blur for {context.Camera.name}.");
                }

                return RenderResult.Execute;
            }
            catch (Exception exception)
            {
                _failed = true;
                EffectsManager.Log.LogError($"EFTEffectManager: RenderStack blur was disabled: {exception}");
                
                return RenderResult.Skip;
            }
        }

        [HideFromIl2Cpp]
        private void QueueBlur(ImageEffectContext context, IReadOnlyList<BlurInstance> blurs)
        {
            RenderTexture source = context.Source;
            RenderTexture destination = context.Destination;
            PrepareTextures(source.width, source.height);

            if (_material == null)
            {
                _material = new Material(Graphic.defaultGraphicMaterial)
                {
                    hideFlags = HideFlags.HideAndDontSave
                };
                _properties = new MaterialPropertyBlock();
            }

            var commands = context.CommandBuffer;
            commands.Blit(source, _work);

            int iteration = 0;
            for (int level = 0; level < _levels.Length; level++)
            {
                while (iteration < LevelIterations[level])
                {
                    commands.Blit(_work, _scratch);
                    commands.Blit(_scratch, _work);
                    iteration++;
                }

                commands.Blit(_work, _levels[level]);
            }

            if (source != destination)
            {
                commands.Blit(source, destination);
            }

            commands.SetRenderTarget(destination);

            Matrix4x4 projection = Matrix4x4.Ortho(0f, 1f, 0f, 1f, -1f, 1f);
            Camera camera = context.Camera;
            Matrix4x4 view = camera.worldToCameraMatrix;
            Matrix4x4 cameraProjection = camera.projectionMatrix;
            commands.SetViewProjectionMatrices(Matrix4x4.identity, projection);

            try
            {
                foreach (BlurInstance blur in blurs)
                {
                    if (!blur.IsVisible || blur.Mesh == null)
                    {
                        continue;
                    }

                    int level = Mathf.RoundToInt(blur.BlurSize * (_levels.Length - 1));
                    Color tint = blur.Color;
                    tint.a *= blur.Alpha;

                    _properties.SetTexture(MainTexId, _levels[level]);
                    _properties.SetColor(ColorId, tint);
                    commands.DrawMesh(blur.Mesh, Matrix4x4.identity, _material, 0, 0, _properties);
                }
            }
            finally
            {
                commands.SetViewProjectionMatrices(view, cameraProjection);
            }
        }

        [HideFromIl2Cpp]
        private void PrepareTextures(int sourceWidth, int sourceHeight)
        {
            int width = Mathf.Max(1, sourceWidth / BaseDivisor);
            int height = Mathf.Max(1, sourceHeight / BaseDivisor);
            if (_work != null && _work.width == width && _work.height == height)
            {
                return;
            }

            ReleaseTextures();
            _work = CreateTexture(width, height);
            _scratch = CreateTexture(Mathf.Max(1, width / 2), Mathf.Max(1, height / 2));
            for (int i = 0; i < _levels.Length; i++)
            {
                _levels[i] = CreateTexture(width, height);
            }
        }

        [HideFromIl2Cpp]
        private static RenderTexture CreateTexture(int width, int height)
        {
            return new RenderTexture(width, height, 0, RenderTextureFormat.RGB111110Float)
            {
                hideFlags = HideFlags.HideAndDontSave,
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
        }

        public void NotifySizeChanged(Vector2Int size)
        {
            // Source dimensions are checked when the stack supplies the next frame
        }

        public void Dispose()
        {
            ReleaseTextures();
            if (_material != null)
            {
                UnityEngine.Object.Destroy(_material);
                _material = null;
            }

            _properties = null;
        }

        [HideFromIl2Cpp]
        private void ReleaseTextures()
        {
            DestroyTexture(ref _work);
            DestroyTexture(ref _scratch);
            for (int i = 0; i < _levels.Length; i++)
            {
                DestroyTexture(ref _levels[i]);
            }
        }

        [HideFromIl2Cpp]
        private static void DestroyTexture(ref RenderTexture texture)
        {
            if (texture != null)
            {
                UnityEngine.Object.Destroy(texture);
                texture = null;
            }
        }
    }

    // Build the fullscreen grid, since we rawdogging shaders here.
    internal static class BlurMesh
    {
        private const int Cells = 32;
        private const int Side = Cells + 1;

        internal static Mesh Create(out int vertexCount)
        {
            var vertices = new Vector3[Side * Side];
            var uvs = new Vector2[vertices.Length];
            var triangles = new int[Cells * Cells * 6];
            vertexCount = vertices.Length;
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

        /// <summary>
        /// Same blur everywhere.
        /// </summary>
        internal static void SetFullScreen(Color[] colors)
        {
            for (int i = 0; i < colors.Length; i++)
            {
                colors[i] = Color.white;
            }
        }

        /// <summary>
        /// Clear center, blurred edges.
        /// </summary>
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
