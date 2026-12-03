using System.Collections.Generic;
using UnityEngine;
using Utage;

namespace XXXL0C.UtagePlugins.AvatarEx
{
    /// <summary>
    /// AvatarExData 単位でフォルダ逆引き辞書・ログ抑制フラグをキャッシュする
    /// OnPostRefresh は口パク中に約10Hzで発火するため、Sprite→Category の逆引きは
    /// 毎回線形走査せずここで構築した辞書を引くだけにする
    /// </summary>
    internal sealed class AvatarExDataCache
    {
        static readonly Dictionary<AvatarExData, AvatarExDataCache> Instances = new Dictionary<AvatarExData, AvatarExDataCache>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            Instances.Clear();
        }

        public static AvatarExDataCache Get(AvatarExData data)
        {
            if (data == null)
            {
                return null;
            }
            if (!Instances.TryGetValue(data, out AvatarExDataCache cache))
            {
                cache = new AvatarExDataCache(data);
                Instances[data] = cache;
            }
            return cache;
        }

        readonly Dictionary<Sprite, AvatarData.Category> spriteToCategory = new Dictionary<Sprite, AvatarData.Category>();
        readonly Dictionary<string, AvatarData.Category> folderToCategory = new Dictionary<string, AvatarData.Category>();
        readonly HashSet<string> loggedKeys = new HashSet<string>();

        AvatarExDataCache(AvatarExData data)
        {
            Build(data);
        }

        void Build(AvatarExData data)
        {
            foreach (AvatarData.Category category in data.categories)
            {
                if (!folderToCategory.TryAdd(category.Name, category))
                {
                    // フォルダ名で設定を引くため、同名フォルダは区別できない。先勝ちにする
                    WarningOnce($"dup-folder:{category.Name}",
                        $"フォルダ名 \"{category.Name}\" が複数あります。拡張設定は先に見つかったフォルダにだけ適用します。", data);
                }

                foreach (Sprite sprite in category.Sprites)
                {
                    if (sprite == null)
                    {
                        continue;
                    }
                    if (!spriteToCategory.TryAdd(sprite, category))
                    {
                        // 同一スプライトが複数フォルダに属している構成（通常は起きない）。先勝ちにする
                        WarningOnce($"dup-sprite:{sprite.GetEntityId()}",
                            $"スプライト \"{sprite.name}\" が複数のフォルダに属しています。先に見つかったフォルダを優先します。", data);
                    }
                }
            }
        }

        /// <summary>
        /// Sprite の参照同一性で所属フォルダ（Category）を引く。見つからなければ null
        /// </summary>
        public AvatarData.Category FindCategory(Sprite sprite)
        {
            if (sprite == null)
            {
                return null;
            }
            spriteToCategory.TryGetValue(sprite, out AvatarData.Category category);
            return category;
        }

        /// <summary>
        /// フォルダ名から Category を引く。同名フォルダがある場合は categories の並び順で先頭のもの
        /// </summary>
        public AvatarData.Category FindCategoryByFolder(string folder)
        {
            if (folder == null)
            {
                return null;
            }
            folderToCategory.TryGetValue(folder, out AvatarData.Category category);
            return category;
        }

        /// <summary>
        /// key ごとに初回のみ警告ログを出す（このキャッシュ＝この AvatarExData の寿命の間だけ抑制）
        /// </summary>
        public void WarningOnce(string key, string message, Object context = null)
        {
            if (!loggedKeys.Add(key))
            {
                return;
            }
            AvatarExLog.Warning(message, context);
        }

        /// <summary>
        /// key ごとに初回のみエラーログを出す
        /// </summary>
        public void ErrorOnce(string key, string message, Object context = null)
        {
            if (!loggedKeys.Add(key))
            {
                return;
            }
            AvatarExLog.Error(message, context);
        }
    }
}
