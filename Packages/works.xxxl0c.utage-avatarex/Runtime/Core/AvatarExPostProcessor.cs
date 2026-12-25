using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Utage;

namespace XXXL0C.UtagePlugins.AvatarEx
{
    /// <summary>
    /// AvatarImage.OnPostRefresh を購読し、パーツ単位のブレンドモード・クリッピングマスクを
    /// 後処理で適用する。AvatarImage 自体は無改造のまま使う。
    /// OnPostRefresh は口パク中に約10Hzで発火するため、この中では new Material・線形走査・
    /// イテレータ確保を避け、キャッシュ済みの情報だけを使うこと
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class AvatarExPostProcessor : MonoBehaviour
    {
        const string LegacyRenderTextureShaderName = "Utage/RenderTexture";

        // マスクを使うパーツ 1件分のマテリアルと、前回適用した状態（変更検知用）
        sealed class MaskedMaterialEntry
        {
            public Material Material;
            public Sprite LastTargetSprite;
            public readonly Sprite[] LastMaskSprites = new Sprite[AvatarExData.MaxClipMaskSources];
            public int LastMaskCount = -1;
            public bool LastInvert;
            public AvatarExBlendMode LastBlendMode;
            public bool LastInvertedAlpha;
            public bool Initialized;
        }

        AvatarImage avatar;
        Material lastAvatarMaterial;
        bool invertedAlpha;
        Transform childRoot;

        readonly List<Image> childImages = new List<Image>();
        readonly Dictionary<string, int> folderSlotCounter = new Dictionary<string, int>();
        readonly Dictionary<(string folder, int slot), MaskedMaterialEntry> maskedMaterials = new Dictionary<(string, int), MaskedMaterialEntry>();
        readonly Sprite[] maskSpriteBuffer = new Sprite[AvatarExData.MaxClipMaskSources];
        readonly SpriteUvLayout[] maskLayoutBuffer = new SpriteUvLayout[AvatarExData.MaxClipMaskSources];

        /// <summary>
        /// AdvGraphicObjectAvatarEx.AddGraphicComponentOnInit から呼ばれる
        /// </summary>
        public void Initialize(AvatarImage avatar)
        {
            if (this.avatar != null)
            {
                this.avatar.OnPostRefresh.RemoveListener(OnPostRefresh);
            }
            this.avatar = avatar;
            if (this.avatar != null)
            {
                this.avatar.OnPostRefresh.AddListener(OnPostRefresh);
            }
        }

        void OnDestroy()
        {
            if (avatar != null)
            {
                avatar.OnPostRefresh.RemoveListener(OnPostRefresh);
            }
            foreach (MaskedMaterialEntry entry in maskedMaterials.Values)
            {
                if (entry.Material != null)
                {
                    Destroy(entry.Material);
                }
            }
            maskedMaterials.Clear();
        }

        void OnPostRefresh()
        {
            AvatarExData avatarExData = avatar.AvatarData as AvatarExData;
            if (avatarExData == null)
            {
                // FileType=Avatar の差し替えで素の AvatarData が刺さっている場合は何もしない
                return;
            }

            AvatarExDataCache cache = AvatarExDataCache.Get(avatarExData);

            if (childRoot == null)
            {
                childRoot = transform.Find("childRoot");
            }
            if (childRoot == null)
            {
                return;
            }

            childImages.Clear();
            childRoot.GetComponentsInChildren(false, childImages);

            if (avatar.Material != lastAvatarMaterial)
            {
                // シェーダー名の取得は文字列を確保するため、マテリアルが変わったときだけ判別する
                lastAvatarMaterial = avatar.Material;
                invertedAlpha = UsesInvertedAlpha(lastAvatarMaterial);
            }
            folderSlotCounter.Clear();
            foreach (Image image in childImages)
            {
                ApplyPart(avatarExData, cache, image);
            }
        }

        /// <summary>
        /// パーツの描画先が、アルファを反転して蓄積する RenderTexture かどうかを返す。
        /// 宴4.3.1以前は RenderTexture 併用時に AvatarImage へ Utage/RenderTexture のマテリアルを設定し、
        /// 4.4.0以降は設定しないため、宴のバージョンを見なくてもこれで判別できる
        /// </summary>
        internal static bool UsesInvertedAlpha(Material avatarMaterial)
        {
            return avatarMaterial != null && avatarMaterial.shader.name == LegacyRenderTextureShaderName;
        }

        void ApplyPart(AvatarExData avatarExData, AvatarExDataCache cache, Image image)
        {
            AvatarData.Category category = cache.FindCategory(image.sprite);
            if (category == null)
            {
                // 所属フォルダ不明のパーツ（AvatarExData に紐づかないスプライト）は Utage 既定のまま
                return;
            }

            string folder = category.Name;
            AvatarExData.FolderExtraSetting setting = avatarExData.FindSetting(folder);
            if (setting == null)
            {
                return;
            }

            bool requestedMask = setting.ClipMaskSourceFolders.Count > 0;
            AvatarExBlendMode blendMode = setting.BlendMode;

            if (blendMode == AvatarExBlendMode.Normal && !requestedMask)
            {
                // AvatarImage が設定したマテリアルをそのまま保持する
                image.enabled = true;
                return;
            }

            // 同一フォルダで複数 Image が同時に存在するケース（マスク対象に OptionTag を許容しているため）に
            // 備え、フォルダ内での出現順をスロット番号にしてマテリアルを個別管理する
            int slotIndex = folderSlotCounter.TryGetValue(folder, out int count) ? count : 0;
            folderSlotCounter[folder] = slotIndex + 1;

            if (!requestedMask)
            {
                image.enabled = true;
                Material sharedMaterial = AvatarExMaterialCache.GetShared(blendMode, invertedAlpha);
                if (sharedMaterial != null)
                {
                    image.material = sharedMaterial;
                }
                return;
            }

            bool maskValid = AvatarExValidation.ValidateSetting(avatarExData, setting, out AvatarExValidation.Result errorResult, out string errorFolder);
            if (!maskValid)
            {
                cache.ErrorOnce(
                    $"mask-invalid:{folder}",
                    $"フォルダ \"{folder}\" のマスク設定が無効です: {AvatarExValidation.ToMessage(errorResult, errorFolder)} マスクなしで表示します。",
                    avatarExData);

                image.enabled = true;
                Material fallbackMaterial = AvatarExMaterialCache.GetShared(blendMode, invertedAlpha);
                if (fallbackMaterial != null)
                {
                    image.material = fallbackMaterial;
                }
                return;
            }

            if (!AvatarExUvTransform.TryGetLayout(image.sprite, out SpriteUvLayout targetLayout))
            {
                // 描画領域が無いスプライトはマスクをかけても見た目が変わらない
                image.enabled = true;
                Material emptyFallback = AvatarExMaterialCache.GetShared(blendMode, invertedAlpha);
                if (emptyFallback != null)
                {
                    image.material = emptyFallback;
                }
                return;
            }

            // マスクソースの現在表示中スプライトを集める
            // None や描画領域の無いソースは除外する（alpha=0扱いと等価）
            int validCount = 0;
            for (int i = 0; i < setting.ClipMaskSourceFolders.Count && validCount < AvatarExData.MaxClipMaskSources; i++)
            {
                if (TryGetCurrentSprite(cache, setting.ClipMaskSourceFolders[i], out Sprite sourceSprite)
                    && AvatarExUvTransform.TryGetLayout(sourceSprite, out SpriteUvLayout sourceLayout))
                {
                    maskSpriteBuffer[validCount] = sourceSprite;
                    maskLayoutBuffer[validCount] = sourceLayout;
                    validCount++;
                }
            }

            if (validCount == 0)
            {
                if (!setting.InvertMask)
                {
                    // 反転していない＝「マスクソースが何も無ければ隠す」が自然
                    image.enabled = false;
                    return;
                }

                // 反転時は 1-0=1 で全面表示になるべきなので、マスクなし扱いで通常表示する
                image.enabled = true;
                Material invertedFallback = AvatarExMaterialCache.GetShared(blendMode, invertedAlpha);
                if (invertedFallback != null)
                {
                    image.material = invertedFallback;
                }
                return;
            }

            image.enabled = true;
            Material material = GetOrCreateMaskedMaterial(folder, slotIndex, blendMode, image.sprite, targetLayout, validCount, setting.InvertMask);
            if (material != null)
            {
                image.material = material;
            }
        }

        Material GetOrCreateMaskedMaterial(string folder, int slotIndex, AvatarExBlendMode blendMode, Sprite targetSprite, in SpriteUvLayout targetLayout, int maskCount, bool invert)
        {
            (string folder, int slotIndex) key = (folder, slotIndex);
            if (!maskedMaterials.TryGetValue(key, out MaskedMaterialEntry entry))
            {
                entry = new MaskedMaterialEntry { Material = AvatarExMaterialCache.CreateMasked(blendMode, invertedAlpha) };
                maskedMaterials[key] = entry;
            }
            if (entry.Material == null)
            {
                return null;
            }

            bool changed = !entry.Initialized
                || entry.LastTargetSprite != targetSprite
                || entry.LastMaskCount != maskCount
                || entry.LastInvert != invert
                || entry.LastBlendMode != blendMode
                || entry.LastInvertedAlpha != invertedAlpha;

            if (!changed)
            {
                for (int i = 0; i < maskCount; i++)
                {
                    if (entry.LastMaskSprites[i] != maskSpriteBuffer[i])
                    {
                        changed = true;
                        break;
                    }
                }
            }

            if (!changed)
            {
                // 前回と完全一致。SetXxx を一切呼ばずスキップ（口パク定常状態での負荷対策）
                return entry.Material;
            }

            if (entry.LastBlendMode != blendMode || entry.LastInvertedAlpha != invertedAlpha || !entry.Initialized)
            {
                AvatarExMaterialCache.ApplyBlendMode(entry.Material, blendMode, invertedAlpha);
            }

            for (int i = 0; i < AvatarExData.MaxClipMaskSources; i++)
            {
                if (i < maskCount)
                {
                    entry.Material.SetTexture(AvatarExShaderIds.MaskTex[i], maskSpriteBuffer[i].texture);
                    entry.Material.SetVector(AvatarExShaderIds.MaskXform[i], AvatarExUvTransform.CalcMaskTransform(targetLayout, maskLayoutBuffer[i]));
                    entry.Material.SetVector(AvatarExShaderIds.MaskBounds[i], maskLayoutBuffer[i].OuterUv);
                }
                entry.LastMaskSprites[i] = i < maskCount ? maskSpriteBuffer[i] : null;
            }

            entry.Material.SetFloat(AvatarExShaderIds.MaskCount, maskCount);
            entry.Material.SetFloat(AvatarExShaderIds.MaskInvert, invert ? 1f : 0f);

            entry.LastTargetSprite = targetSprite;
            entry.LastMaskCount = maskCount;
            entry.LastInvert = invert;
            entry.LastBlendMode = blendMode;
            entry.LastInvertedAlpha = invertedAlpha;
            entry.Initialized = true;

            return entry.Material;
        }

        /// <summary>
        /// 指定フォルダ（OptionTag 以外。呼び出し前に検証済みであること）の現在表示中スプライトを取得する。
        /// フォルダ自体が見つからなければfalse、見つかったが現在Noneパターンでspriteがない場合は
        /// trueかつsprite=nullを返す
        /// </summary>
        bool TryGetCurrentSprite(AvatarExDataCache cache, string folder, out Sprite sprite)
        {
            sprite = null;
            AvatarData.Category category = cache.FindCategoryByFolder(folder);
            if (category == null)
            {
                return false;
            }

            // パターンはタグ単位で指定されるため、フォルダの所属タグでパターン名を引く
            foreach (AvatarPattern.PartternData partternData in avatar.AvatarPattern.DataList)
            {
                if (partternData.Tag != category.Tag)
                {
                    continue;
                }
                sprite = category.GetSprite(partternData.PatternName);
                return true;
            }
            return false;
        }
    }
}
