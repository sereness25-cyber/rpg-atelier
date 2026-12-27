# 開発ルール (開発者向けメモ)

## Web 版と Unity 版は常に同じ機能にそろえる

RPGスタジオには2つの版があります。

| | 場所 | 内容 |
| --- | --- | --- |
| Web 版 (スマホ) | `*.js` | `engine.js` ゲーム本体 / `editor.js` エディター / `data.js` データと計算 |
| Unity 版 (パソコン) | `unity/Assets/RPGAtelier/` | `Scripts/` ゲーム本体 / `Editor/` エディター |

**どちらかに機能を追加したら、もう一方にも同じ機能を追加します。** 片方だけで終わらせないでください。

チェックリスト:

1. ゲームの動作 (`engine.js`) を変更した → `Scripts/Engine.*.cs` と `RpgEngine.cs` も変更する
2. 計算 (成長曲線・敵の能力値など、`data.js`) を変更した → `Scripts/GameData.cs` も変更する
3. イベントコマンド (`editor.js` の `CMDS`) を追加・変更した
   → ① `Scripts/Engine.Core.cs` の `Exec` に処理を追加する
   → ② `Editor/atelier_defs.json` を作り直す (Web 版の定義を書き出す)
   → ③ 新しい入力の種類 (`t`) なら、`Editor/AtelierWindow.Fields.cs` の `CmdFields` に追加する
4. データの項目 (仲間・敵・アイテム・スキル) を追加した → `Editor/AtelierWindow.Data.cs` のフォームにも追加する
5. 新しい画像 (タイル・キャラ・オブジェクト) を追加した → `unity-export.js` で書き出されるか確認する
6. ゲームのファイル形式 (`.rpg.json`) は両方で共通。Web ⇄ Unity で読み込み・書き出しができること
7. エディターの文言は両方で同じ書き方にそろえる (漢字まじりの自然な文。ゲーム中のメッセージは対象外)
8. `unity/Assets/RPGAtelier/version.txt` のバージョンを1つ上げる (Unity の自動アップデートがこれを参照します)
9. 最後に `rpg-atelier-unity.zip` を作り直す

## テスト方法

- Web 版: Playwright (iPhone 13) で動かして、エラーがないこと
- Unity 版: C# がコンパイルできること (Unity の参照 DLL で `dotnet build`)。計算結果が Web 版と同じになること
