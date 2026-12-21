# RPGアトリエ for Unity (だい1だん: 遊ぶ)

RPGアトリエで作ったゲームを、パソコンの **Unity** で遊べるようにするセットです。
マップ・会話・顔イラスト・お店・宿屋・たたかい・イベント・音楽まで、アプリと おなじように 動きます。

## つかいかた

1. **Unity Hub** で 新しいプロジェクトを作る
   - Unity 6 (2021.3 以降なら OK)
   - テンプレートは「Universal 2D」か「2D (Built-In)」
2. この `unity/Assets` フォルダの中身を、作ったプロジェクトの `Assets` フォルダに **まるごと コピー**
   - `Assets/RPGAtelier` … 動かすプログラムと 文字(フォント)
   - `Assets/StreamingAssets/Games/rpg_sample` … おためしゲーム
3. Unity にもどって、上の **▶ (Play)** を押す
4. Game の画面を いちど クリックしてから、キーボードで遊ぶ

シーンに 何も置かなくても、▶ を押すだけで 自動で 起動します。

## そうさ

| キー | はたらき |
| --- | --- |
| ↑↓←→ / WASD | あるく・えらぶ |
| Z / Enter / スペース | しらべる・けってい (A) |
| X / Esc / Backspace | メニュー・もどる (B) |

## 自分のゲームを 入れる

1. RPGアトリエで ゲームの「…」→ **🎮 Unity用に書き出す (.zip)**
2. できた zip を パソコンで ひらく
3. 中の `rpg_○○○` フォルダを `Assets/StreamingAssets/Games/` に入れる
4. ▶ を押す (ゲームが 2つ以上あるときは、さいしょに えらぶ画面が出ます)

## パソコン用のアプリにする

`File → Build Profiles` (古い Unity は `Build Settings`) で Windows か Mac をえらんで **Build**。
できたアプリは、Unity がなくても 遊べます。セーブは パソコンの中に保存されます。

## 中身 (プログラムを読みたい人へ)

| ファイル | 役目 |
| --- | --- |
| `Boot.cs` | 起動・ゲームをえらぶ画面 |
| `GameData.cs` | 書き出したゲームの読みこみ・成長曲線や敵の強さの計算 |
| `Engine.Core.cs` | 待つしくみ・マップ・イベントの命令 |
| `Engine.UI.cs` | 会話・選択肢・メニュー・お店・宿屋 |
| `Engine.Battle.cs` | たたかい |
| `RpgEngine.cs` | タイトル・セーブ・画面に描く・毎フレームの動き |
| `Synth.cs` | ピコピコ音 (効果音とBGMを その場で作る) |
| `Gfx.cs` | 240×176 の画面に 絵と文字を描く道具 |
| `JV.cs` | JSON を読み書きする道具 |

## これから

- だい2だん: Unity の中で マップを作る (マップエディタ)
- だい3だん: 仲間・敵・アイテム・イベントを Unity の中で作る

フォント: DotGothic16 (SIL Open Font License 1.1 / `Resources/OFL.txt`)
