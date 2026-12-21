# 作るときの きまり (開発メモ)

## Web版と Unity版は いつも そろえる

RPGアトリエには 2つの 版があります。

| | 場所 | 中身 |
| --- | --- | --- |
| Web版 (スマホ) | `*.js` | `engine.js` 遊ぶ / `editor.js` 作る / `data.js` データと計算 |
| Unity版 (パソコン) | `unity/Assets/RPGAtelier/` | `Scripts/` 遊ぶ / `Editor/` 作る |

**どちらかに 機能を足したら、もう片方にも 同じ機能を 入れる。** 片方だけで 終わらせない。

チェックリスト:

1. ゲームの うごき (`engine.js`) を変えた → `Scripts/Engine.*.cs` と `RpgEngine.cs` も変える
2. 計算 (成長曲線・敵の強さなど `data.js`) を変えた → `Scripts/GameData.cs` も変える
3. コマンド (`editor.js` の `CMDS`) を足した・変えた
   → ① `Scripts/Engine.Core.cs` の `Exec` に うごきを足す
   → ② `Editor/atelier_defs.json` を 作りなおす (Web版の 定義を 書き出す)
   → ③ 新しい入力の種類 (`t`) なら `Editor/AtelierWindow.Fields.cs` の `CmdFields` に足す
4. データの項目 (仲間・敵・アイテム・わざ) を足した → `Editor/AtelierWindow.Data.cs` のフォームにも足す
5. 新しい絵 (タイル・キャラ・もの) を足した → `unity-export.js` で 書き出されるか たしかめる
6. ゲームの ファイルの形 (`.rpg.json`) は 両方で おなじ。Web ⇄ Unity で 読みこみ・書き出しが できること
7. `unity/Assets/RPGAtelier/version.txt` の 版を 1つ 上げる (Unity の 自動更新が これを 見る)
8. さいごに `rpg-atelier-unity.zip` を 作りなおす

## ためし方

- Web版: Playwright (iPhone 13) で うごかして、エラーが ないこと
- Unity版: C# が コンパイルできること (Unity の 参照DLL で `dotnet build`)。計算は Web版と おなじ 結果になること
