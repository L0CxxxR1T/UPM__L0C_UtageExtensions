# Utage CharacterColor 拡張プラグイン

宴のCharacterシートに列を1つ足して、パターンごとに「固有カラー」を持たせるプラグインです。
`SpeakerColorApplier`を付けたUI（名前欄の背景など）の色が、話しているキャラのパターンの色に切り替わります。

## 機能

- Characterシートの独自列（既定`Color`）に、パターンごとの色を書ける
- 色が空欄のパターンは、同じキャラの直前のパターンの色を引き継ぐ
- `SpeakerColorApplier`が、ページが切り替わるたびに話しているキャラの色を`Graphic`（`Image`、`Text`、`TextMeshProUGUI`など）に反映する
- メッセージウィンドウを複数使う構成では、ウィンドウごとにそのウィンドウの話者の色を反映できる
- 地の文のページや、色が決まっていないキャラのときは、コンポーネントに設定した既定色に戻す
- 反映するのはRGBだけで、アルファは`Graphic`側の値を保つ
- 宴本体（`Assets/Utage`以下）は改変しない

## 前提条件

- Unity 6000.3.25f1 / 宴 4.3.1
- asmdef構成
  - Runtime `XXXL0C.UtagePlugins.CharacterColor`は`Utage`を参照する

## セットアップ手順

### 1. Characterシートに色を書く

Characterシートに`Color`列を足し、パターンの行に色を書きます。

```csv
CharacterName,NameText,Pattern,FileName,Color
みお,みお,通常,mio.png,#FF8080
,,笑い,mio_smile.png,
,,怒り,mio_angry.png,#FF4040
太郎,太郎,通常,taro.png,#80A0FF
```

- 書式は`#RRGGBB`、`#RRGGBBAA`、または宴の色名（`red`、`blue`など小文字）です。アルファを書いても反映されません
- 上の例では「笑い」は直前の「通常」の`#FF8080`を引き継ぎます
- キャラの最初のパターンより前には遡らないので、最初のパターンが空欄だとそのパターンは色なしになります
- 条件分岐（`Conditional`）用にキャラ名とパターンを空欄にした継続行の`Color`は読みません。パターンの先頭行に書いてください
- 列名は`SpeakerColorApplier`の`Column Name`で変えられます。列名を変えたコンポーネントを複数置けば、1パターンに複数の色を持たせることもできます

シートを編集したら、ほかのシートと同じようにインポートし直してください。

### 2. 反映先にコンポーネントを付ける

1. 色を変えたいUI（メッセージウィンドウの名前欄の背景など）に`SpeakerColorApplier`を追加します
   - `Add Component > UtageCharacterColor > Speaker Color Applier`
2. 次の項目を設定します

| 項目 | 内容 |
|---|---|
| Engine | シーンの`AdvEngine` |
| Graphic | 色を変える`Graphic`（`Image`など） |
| Column Name | 色を書いた列名。既定は`Color` |
| Default Color | 地の文や、色が決まっていないキャラのときの色 |
| Message Window | 色を追いかけるメッセージウィンドウのGameObject。未設定なら、どのウィンドウに表示されても現在のページの話者を反映する |

`Engine`と`Graphic`は必須です。未設定だと初めて有効化したときに例外になります。

メッセージウィンドウを1つしか使わないなら`Message Window`は空のままで構いません。複数のウィンドウを使い分けるときは、各ウィンドウの名前欄などに`SpeakerColorApplier`を付け、`Message Window`にそのウィンドウのGameObject（宴の`AdvUguiMessageWindow`が付いたもの）を指定します。宴はウィンドウをGameObject名で区別しているため、ウィンドウ同士で名前を重複させないでください。

### 3. 動作確認

シナリオを再生し、キャラのセリフで色が切り替わることと、Consoleに`[UtageCharacterColor]`のエラーが出ないことを確認してください。

## 動作の仕組み

- `SpeakerColorApplier`は`AdvEngine.OnPageTextChange`を購読し、発火のたびに`AdvPage.CharacterInfo`のキャラ名とパターン名で色を引いて`Graphic.color`に代入します
- `Message Window`を指定したときは、そのウィンドウが現在のページのウィンドウのときだけ反映します。ほかのウィンドウに表示されたページでは色を変えません
- `AdvMessageWindowManager`の`OnChangeActiveWindows`と`OnReset`も購読します。ウィンドウが非アクティブになったときと、エンジンのリセット時には既定色に戻します
- 名前欄は話者がいないと非表示になることが多いため、購読は`OnEnable`/`OnDisable`ではなく`Awake`/`OnDestroy`で付け外しし、非表示の間も話者を追います
- 色の表は`CharacterColorSource`が`AdvCharacterSetting.List`から作ります。章の追加ロードで行が増えたときは、件数と末尾の要素の変化を見て作り直します
- パターンを省略したセリフでは、そのキャラが表示中なら表示中のパターンの色を使います。宴は表示中のキャラを描き直さず元のパターンのまま残すためです。表示されていなければ、宴の既定と同じくキャラの最初のパターンの色を使います

## トラブルシューティング

### `[UtageCharacterColor] Color列の値「...」を色として解析できません。`

`Color`列の値が書式に合っていません。ログに出ているシート名と行番号のセルを直してください。解析できなかったセルは空欄として扱い、直前のパターンの色を引き継ぎます。

### 色が変わらない

- `Column Name`とCharacterシートの列名が一致しているか確認してください
- シートを編集したあとにインポートし直したか確認してください

## 制限事項

- 反映先は「現在のページで話しているキャラ」だけです。立ち絵側や、特定のキャラを指定して反映する機能はありません
- 宴のセーブデータは各ウィンドウの話者をキャラ名だけで保存し、パターンは保存しません。このためロード直後は、現在のページ以外のウィンドウの色を表示中の立ち絵のパターン（表示されていなければ最初のパターン）から決めます。セーブ時と違うパターンの色になることがあります
- 色の切り替えにフェードはありません
