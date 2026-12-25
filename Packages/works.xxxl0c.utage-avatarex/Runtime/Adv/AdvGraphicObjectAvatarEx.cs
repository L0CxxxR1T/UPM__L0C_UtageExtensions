using Utage;

namespace XXXL0C.UtagePlugins.AvatarEx
{
    /// <summary>
    /// FileType=AvatarEx（設定により FileType=Avatar も）用のグラフィックオブジェクト
    /// AvatarImage は無改造のまま使い、同じ GameObject に AvatarExPostProcessor を追加して
    /// パーツ単位のブレンドモード・クリッピングマスクを後処理で適用する
    /// </summary>
    public class AdvGraphicObjectAvatarEx : AdvGraphicObjectAvatar
    {
        protected override void AddGraphicComponentOnInit()
        {
            base.AddGraphicComponentOnInit();

            AvatarExPostProcessor postProcessor = gameObject.AddComponent<AvatarExPostProcessor>();
            postProcessor.Initialize(Avatar);
        }
    }
}
