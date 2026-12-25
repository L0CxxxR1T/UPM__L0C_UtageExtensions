# UtageExtensions

ノベルゲームエンジン「宴(Utage)」向けの拡張プラグイン集です。各プラグインは独立したUPMパッケージなので、必要なものだけを導入できます。

## パッケージ一覧

| パッケージ | 概要 |
| --- | --- |
| [FMOD](Packages/works.xxxl0c.utage-fmod/README.md)<br>`works.xxxl0c.utage-fmod` | 宴のBGM/Ambience/SE/Voiceの再生をFMOD Studio経由に差し替えます。シナリオからFMODパラメータを操作する`FmodParam`コマンドも追加します。 |
| [Google Sheets](Packages/works.xxxl0c.utage-gsheets/README.md)<br>`works.xxxl0c.utage-gsheets` | Googleスプレッドシートをシナリオソースとして読み込むEditor拡張です。 |
| [AvatarEx](Packages/works.xxxl0c.utage-avatarex/README.md)<br>`works.xxxl0c.utage-avatarex` | Avatarのパーツ単位にブレンドモードとクリッピングマスクを追加します。 |
| [CharacterColor](Packages/works.xxxl0c.utage-charactercolor/README.md)<br>`works.xxxl0c.utage-charactercolor` | Characterシートのパターンごとに固有カラーを持たせ、話しているキャラの色をUIやTextMeshProの一部の文字に反映します。 |

機能の詳細やセットアップ手順、制限事項は、各パッケージのREADMEにまとめています。

## 動作環境

- Unity 6000.3.25f1以降
- 宴 4.3.1（AvatarExとFMODのパッケージは4.4.0にも対応）
- FMOD for Unity 2.03（FMODパッケージのみ）

宴はUPMパッケージではないため、各パッケージの依存関係に含められません。Asset Storeから購入し、パッケージを導入する前にプロジェクトへインポートしてください。宴が入っていない状態で導入すると、コンパイルエラーになります。

## インストール

Unityの`Window > Package Manager`を開き、左上の「+」から「Install package from git URL...」を選んで、導入したいパッケージのURLを入力してください。

### FMOD

```
https://github.com/L0CxxxR1T/UPM__L0C_UtageExtensions.git?path=Packages/works.xxxl0c.utage-fmod#release
```

FMOD for Unity 2.03（`com.fmod.fmod-for-unity.v203`）は依存パッケージとして自動で導入されます。導入後は`FMOD > Edit Settings`でFMOD Studioプロジェクトのパスを設定してください。

### Google Sheets

```
https://github.com/L0CxxxR1T/UPM__L0C_UtageExtensions.git?path=Packages/works.xxxl0c.utage-gsheets#release
```

読み込むスプレッドシートごとに、Google Apps Scriptのウェブアプリをデプロイする必要があります。手順は[README](Packages/works.xxxl0c.utage-gsheets/README.md)を参照してください。

### AvatarEx

```
https://github.com/L0CxxxR1T/UPM__L0C_UtageExtensions.git?path=Packages/works.xxxl0c.utage-avatarex#release
```

### CharacterColor

```
https://github.com/L0CxxxR1T/UPM__L0C_UtageExtensions.git?path=Packages/works.xxxl0c.utage-charactercolor#release
```

### manifest.jsonに直接書く場合

`Packages/manifest.json`の`dependencies`に、使うパッケージの行を追加してください。

```json
{
  "dependencies": {
    "works.xxxl0c.utage-fmod": "https://github.com/L0CxxxR1T/UPM__L0C_UtageExtensions.git?path=Packages/works.xxxl0c.utage-fmod#release",
    "works.xxxl0c.utage-gsheets": "https://github.com/L0CxxxR1T/UPM__L0C_UtageExtensions.git?path=Packages/works.xxxl0c.utage-gsheets#release",
    "works.xxxl0c.utage-avatarex": "https://github.com/L0CxxxR1T/UPM__L0C_UtageExtensions.git?path=Packages/works.xxxl0c.utage-avatarex#release",
    "works.xxxl0c.utage-charactercolor": "https://github.com/L0CxxxR1T/UPM__L0C_UtageExtensions.git?path=Packages/works.xxxl0c.utage-charactercolor#release"
  }
}
```

### バージョンを固定する場合

上のURLは`release`ブランチの最新版を指します。バージョンを固定したい場合は、末尾の`#release`をリリースのタグ名に置き換えてください。タグ名は`<パッケージの接頭辞>v<バージョン>`の形式です。

| パッケージ | 接頭辞 | 例 |
| --- | --- | --- |
| FMOD | `utage-fmod-` | `#utage-fmod-v0.2.0` |
| Google Sheets | `utage-gsheets-` | `#utage-gsheets-v0.1.1` |
| AvatarEx | `utage-avatarex-` | `#utage-avatarex-v0.3.0` |
| CharacterColor | `utage-charactercolor-` | `#utage-charactercolor-v0.3.0` |

公開中のバージョンと変更内容は[Releases](https://github.com/L0CxxxR1T/UPM__L0C_UtageExtensions/releases)で確認できます。

## リポジトリの構成

このリポジトリは、パッケージを開発するためのUnityプロジェクトです。各プラグインは`Packages/`配下の埋め込みパッケージとして置いています。

宴は再配布できないため、`Assets/Utage/`と、宴のアセットを使うデモ`Assets/L0C_ExtensionsDemo/`はリポジトリに含めていません。クローンしたプロジェクトを開く場合は、先に宴をインポートしてください。

## ライセンス

[MIT License](LICENSE)で公開しています。対象はこのリポジトリのコードだけで、宴とFMOD for Unityはそれぞれのライセンスに従います。
