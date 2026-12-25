using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;

namespace XXXL0C.UtagePlugins.AvatarEx.Tests.EditMode
{
    public sealed class AvatarExBlendTest
    {
        const string INVERTED_ALPHA = "INVERTED_ALPHA";
        const int SIZE = 4;
        const float TOLERANCE = 0.02f;

        static readonly Color BACKGROUND = Color.blue;
        static readonly Color BODY = new Color(0.8f, 0.4f, 0.2f, 1f);

        readonly List<Object> _created = new List<Object>();
        RenderTexture _previousActive;

        [SetUp]
        public void SetUp()
        {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
            {
                Assert.Ignore("描画デバイスが無い環境では合成結果を確認できません。");
            }
            _previousActive = RenderTexture.active;
        }

        [TearDown]
        public void TearDown()
        {
            RenderTexture.active = _previousActive;
            foreach (Object created in _created)
            {
                Object.DestroyImmediate(created);
            }
            _created.Clear();
        }

        [Test]
        public void RenderTextureを経由しても直接描画と同じ色になる(
            [Values] AvatarExBlendMode mode, [Values(0.5f, 1f)] float partAlpha, [Values] bool invertedAlpha)
        {
            Material displayMaterial = Track(new Material(Shader.Find("Utage/DrawByRenderTexture")));
            // キーワードの無い宴4.3.1以前のシェーダーは、常に反転したアルファとして表示する
            bool canSwitchAlpha = displayMaterial.shader.keywordSpace.FindKeyword(INVERTED_ALPHA).isValid;
            if (!canSwitchAlpha && !invertedAlpha)
            {
                Assert.Ignore("この宴のバージョンのRenderTextureは、通常のアルファを使いません。");
            }
            if (canSwitchAlpha && invertedAlpha)
            {
                displayMaterial.EnableKeyword(INVERTED_ALPHA);
            }

            Texture2D body = CreateTexture(BODY);
            Texture2D part = CreateTexture(new Color(0.5f, 0.5f, 0.5f, partAlpha));
            Material defaultMaterial = Track(new Material(Shader.Find("UI/Default")));
            Material partMaterial = Track(AvatarExMaterialCache.CreateMasked(mode, false));

            RenderTexture direct = CreateTarget(BACKGROUND);
            Draw(direct, defaultMaterial, body);
            Draw(direct, partMaterial, part);

            Material spaceBodyMaterial = invertedAlpha
                ? Track(new Material(Shader.Find("Utage/RenderTexture")))
                : defaultMaterial;
            RenderTexture space = CreateTarget(invertedAlpha ? Color.black : Color.clear);
            Draw(space, spaceBodyMaterial, body);
            Draw(space, Track(AvatarExMaterialCache.CreateMasked(mode, invertedAlpha)), part);
            RenderTexture screen = CreateTarget(BACKGROUND);
            Draw(screen, displayMaterial, space);

            AssertColor(ReadPixel(direct), ReadPixel(screen));
        }

        [TestCase("Utage/RenderTexture", true)]
        [TestCase("UI/Default", false)]
        public void 宴が設定したシェーダーからアルファの蓄積方式を判別する(string shaderName, bool expected)
        {
            Material material = Track(new Material(Shader.Find(shaderName)));

            Assert.That(AvatarExPostProcessor.UsesInvertedAlpha(material), Is.EqualTo(expected));
        }

        [Test]
        public void マテリアルが未設定なら通常のアルファと判別する()
        {
            Assert.That(AvatarExPostProcessor.UsesInvertedAlpha(null), Is.False);
        }

        [Test]
        public void マスクの外側は描かれない([Values] AvatarExBlendMode mode)
        {
            RenderTexture target = CreateTarget(BODY);

            Draw(target, CreateMaskedMaterial(mode, 0f), CreateTexture(Color.gray));

            AssertColor(BODY, ReadPixel(target));
        }

        [Test]
        public void マスクの内側はマスクなしと同じ色になる([Values] AvatarExBlendMode mode)
        {
            Texture2D part = CreateTexture(Color.gray);
            RenderTexture expected = CreateTarget(BODY);
            RenderTexture actual = CreateTarget(BODY);

            Draw(expected, Track(AvatarExMaterialCache.CreateMasked(mode, false)), part);
            Draw(actual, CreateMaskedMaterial(mode, 1f), part);

            AssertColor(ReadPixel(expected), ReadPixel(actual));
        }

        Material CreateMaskedMaterial(AvatarExBlendMode mode, float maskAlpha)
        {
            Material material = Track(AvatarExMaterialCache.CreateMasked(mode, false));
            material.SetTexture(AvatarExShaderIds.MaskTex[0], CreateTexture(new Color(1f, 1f, 1f, maskAlpha)));
            material.SetFloat(AvatarExShaderIds.MaskCount, 1f);
            return material;
        }

        T Track<T>(T created) where T : Object
        {
            _created.Add(created);
            return created;
        }

        Texture2D CreateTexture(Color color)
        {
            Texture2D texture = Track(new Texture2D(1, 1, TextureFormat.RGBA32, false, true));
            texture.SetPixel(0, 0, color);
            texture.Apply();
            return texture;
        }

        RenderTexture CreateTarget(Color clearColor)
        {
            RenderTexture target = Track(new RenderTexture(SIZE, SIZE, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear));
            RenderTexture.active = target;
            GL.Clear(true, true, clearColor);
            // アクティブなまま破棄すると警告が出る
            RenderTexture.active = null;
            return target;
        }

        static void Draw(RenderTexture target, Material material, Texture texture)
        {
            RenderTexture.active = target;
            material.mainTexture = texture;
            // Canvas を通さず描くため、Canvas が設定する深度テストとクリップ範囲の値を自前で入れる
            material.SetFloat("unity_GUIZTestMode", (float)CompareFunction.Always);
            material.SetVector("_ClipRect", new Vector4(-1f, -1f, 2f, 2f));
            GL.PushMatrix();
            GL.LoadOrtho();
            material.SetPass(0);
            GL.Begin(GL.QUADS);
            GL.Color(Color.white);
            GL.TexCoord2(0f, 0f);
            GL.Vertex3(0f, 0f, 0f);
            GL.TexCoord2(0f, 1f);
            GL.Vertex3(0f, 1f, 0f);
            GL.TexCoord2(1f, 1f);
            GL.Vertex3(1f, 1f, 0f);
            GL.TexCoord2(1f, 0f);
            GL.Vertex3(1f, 0f, 0f);
            GL.End();
            GL.PopMatrix();
            RenderTexture.active = null;
        }

        Color ReadPixel(RenderTexture target)
        {
            Texture2D texture = Track(new Texture2D(SIZE, SIZE, TextureFormat.RGBA32, false, true));
            RenderTexture.active = target;
            texture.ReadPixels(new Rect(0f, 0f, SIZE, SIZE), 0, 0);
            RenderTexture.active = null;
            return texture.GetPixel(1, 1);
        }

        static void AssertColor(Color expected, Color actual)
        {
            for (int i = 0; i < 4; i++)
            {
                Assert.That(actual[i], Is.EqualTo(expected[i]).Within(TOLERANCE), $"[{i}] expected: {expected}, actual: {actual}");
            }
        }
    }
}
