using System;
using UnityEngine;
using Utage;

namespace XXXL0C.UtagePlugins.AvatarEx
{
    /// <summary>
    /// FileType=AvatarEx（と、設定により FileType=Avatar）を AdvGraphicObjectAvatarEx に割り当てるための登録マネージャー
    /// Utage の AdvEngine と同じヒエラルキー配下（子でも可）に AddComponent すること
    /// </summary>
    [AddComponentMenu("UtageAvatarEx/Avatar Ex Custom Command Manager")]
    public sealed class AvatarExCustomCommandManager : AdvCustomCommandManager
    {
        public const string FileTypeAvatarEx = "AvatarEx";

        [SerializeField]
        [Tooltip("FileType=Avatar も AvatarEx として扱います。FileName に AvatarExData を指定すればブレンドモード・マスクが反映され、通常の AvatarData の場合は従来どおり表示されます。")]
        bool overrideAvatarFileType = true;

        // コールバックは破棄済みインスタンスを掴まないよう static メソッドにしているため、設定値も static に写す
        static bool overrideAvatar;

        public override void OnBootInit()
        {
            overrideAvatar = overrideAvatarFileType;

            // PlayMode開始のたびに CallbackCreateCustom は null にリセットされるため毎回登録し直す
            // エディタでのシナリオインポート時にも OnBootInit は呼ばれるため、多重登録を避けて -=; += する
            AdvGraphicInfo.CallbackCreateCustom -= OnCreateCustom;
            AdvGraphicInfo.CallbackCreateCustom += OnCreateCustom;
        }

        // AdvEngine.OnDestroy は CallbackCreateCustom をクリアしないため、
        // 破棄済みインスタンスへの参照が残らないよう static メソッドを登録する
        static void OnCreateCustom(string fileType, ref Type type)
        {
            if (fileType == FileTypeAvatarEx)
            {
                type = typeof(AdvGraphicObjectAvatarEx);
                return;
            }

            // 他のプラグインが先に Avatar を差し替えていたら、そちらを優先する
            if (overrideAvatar && type == null && fileType == AdvGraphicInfo.FileTypeAvatar)
            {
                type = typeof(AdvGraphicObjectAvatarEx);
            }
        }
    }
}
