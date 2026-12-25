using UnityEngine;

namespace XXXL0C.UtagePlugins.AvatarEx
{
    /// <summary>
    /// AvatarEx-BlendableUI マテリアルの生成・キャッシュ
    /// マスクを使わないパーツは BlendMode×アルファの蓄積方式 ごとの共有マテリアルを使い回し、
    /// マスクを使うパーツのみ個別インスタンスを生成する。OnPostRefresh（口パク中は約10Hz）から
    /// 呼ばれる前提のため、キャッシュ済みなら new Material しない
    /// </summary>
    internal static class AvatarExMaterialCache
    {
        const string ShaderName = "UtageExtension/AvatarEx/BlendableUI";
        const int BlendModeCount = 4; // AvatarExBlendMode の要素数

        static Shader cachedShader;
        static bool shaderLoadFailedLogged;
        static Material[,] shared; // [blendMode, invertedAlpha(0/1)]

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            cachedShader = null;
            shaderLoadFailedLogged = false;
            shared = null;
        }

        static Shader GetShader()
        {
            if (cachedShader != null)
            {
                return cachedShader;
            }
            cachedShader = Shader.Find(ShaderName);
            if (cachedShader == null && !shaderLoadFailedLogged)
            {
                shaderLoadFailedLogged = true;
                AvatarExLog.Error($"シェーダー '{ShaderName}' が見つかりません。Resources 配下に配置されているか確認してください。");
            }
            return cachedShader;
        }

        /// <summary>
        /// マスクを使わないパーツ用の共有マテリアルを取得する（存在しなければ生成してキャッシュ）
        /// </summary>
        public static Material GetShared(AvatarExBlendMode mode, bool invertedAlpha)
        {
            Shader shader = GetShader();
            if (shader == null)
            {
                return null;
            }

            if (shared == null)
            {
                shared = new Material[BlendModeCount, 2];
            }

            int modeIndex = (int)mode;
            int alphaIndex = invertedAlpha ? 1 : 0;
            Material material = shared[modeIndex, alphaIndex];
            if (material == null)
            {
                material = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
                ApplyBlendMode(material, mode, invertedAlpha);
                material.SetFloat(AvatarExShaderIds.MaskCount, 0f);
                shared[modeIndex, alphaIndex] = material;
            }
            return material;
        }

        /// <summary>
        /// マスクを使うパーツ用のマテリアルインスタンスを新規生成する（呼び出し側でキャッシュして使い回すこと）
        /// </summary>
        public static Material CreateMasked(AvatarExBlendMode mode, bool invertedAlpha)
        {
            Shader shader = GetShader();
            if (shader == null)
            {
                return null;
            }
            Material material = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
            ApplyBlendMode(material, mode, invertedAlpha);
            return material;
        }

        public static void ApplyBlendMode(Material material, AvatarExBlendMode mode, bool invertedAlpha)
        {
            AvatarExShaderIds.ColorBlendPreset preset = AvatarExShaderIds.GetColorBlend(mode);
            material.SetFloat(AvatarExShaderIds.ColorOp, preset.ColorOp);
            material.SetFloat(AvatarExShaderIds.SrcBlendRGB, preset.SrcRGB);
            material.SetFloat(AvatarExShaderIds.DstBlendRGB, preset.DstRGB);
            material.SetFloat(AvatarExShaderIds.SrcBlendA, AvatarExShaderIds.GetSrcBlendA(invertedAlpha));
        }
    }
}
