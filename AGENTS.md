## 応答・コミュニケーション規則
- **敬語・前置き・挨拶の禁止**: 簡潔な事実報告と選択肢・確認の提示のみを行うこと。

## Quick Commands
- **ユニットテスト（フル実行）**: `pwsh -File run_tests.ps1`（Windows）/ `bash ./run_tests.sh`（Linux）
  - モック生成を伴うため `ExtremeRoles.UnitTest` への `dotnet test` 単体実行は不可（`ExtremeRoles.DebugApi.UnitTest` の単体実行のみ可）。
- **Python テスト・静的チェック**:
  - `uv run pytest scripts/tests`
  - `uv run ruff check scripts`
  - `uv run ty check --extra-search-path scripts/translation scripts/translation`

## 絶対不変の技術制約
- `UnityEngine.Object` 継承型への `?.` / `??` / `is null` / `is not null` / `is Object` は禁止（`== null` / `!= null` のみ）。
- `HarmonyPatch` 対象 IL2CPP メソッド引数の `Action` は `Il2CppSystem.Action` を使用する（`System.Action` は SafeMode 起動の原因になる）。
- テストで static モック状態（`Mock*Helper.Instance`、`PlayerControl.LocalPlayer.PlayerId` 等）を上書きした場合は、`Dispose()` で必ず復元する。

## 開発・安全境界ルール
1. **既存設計の尊重・根拠確認**:
   - 既存の設計意図（演出曲線・振幅、オプション名の識別プレフィックス、偽装仕様、陣営制約、ランダム性など）を勝手に削らず、疑問があれば実装前にユーザーへ確認する。
   - 「ビルド成功」「ログエラー 0 件」だけで完了・原因断定せず、実ログ・呼び出しチェーン・状態遷移・生成物・画面表示を確認して根拠を示す。
2. **承認境界・Git 安全**:
   - `/plan` や選択肢提示への相槌だけで実装着手せず、計画更新のみか実装まで進めるか確認境界を守る。
   - 無関係な未追跡ファイルを巻き込むため `git add -A` は禁止し、明示パスでステージングする。
   - コミット・cherry-pick 前に `git branch --show-current` でブランチを確認し、ユーザー指示なしに `push` しない。ユーザーによる並行編集を巻き戻さない。
3. **コードレビュー**:
   - 実装・テスト完了後、まず同一モデル（`inherit`）で [CODE_REVIEW.md](./doc/dev/CODE_REVIEW.md) のチェックリストを検証する。
   - 機能追加・複数ファイル変更時の最終敵対的レビュー段階でのみ、上位モデル使用可否をユーザーへ 1 回確認する（セルフレビューのみで「敵対的レビュー完了」と報告しない）。

## タスク別リファレンス・スキル索引
まず対象コードを確認し、該当するタスクのドキュメント・スキルを参照する。

| タスク種別 | 参照先 | 主な内容 |
| :--- | :--- | :--- |
| C# 実装・リファクタ・レビュー | [extreme-roles-csharp-style](./.agents/skills/extreme-roles-csharp-style/SKILL.md) | C# 15 方針、DI/`*PatchBody`、命名・規約、Unity/IL2CPP 注意点 |
| 役職の新規実装・改修 | [doc/dev/role/01_overview.md](./doc/dev/role/01_overview.md) | Role / AbilityHandler / StatusModel / Visual 分割、登録・翻訳手順 |
| ビルド・テスト・翻訳・CI | [extreme-roles-build-and-test](./.agents/skills/extreme-roles-build-and-test/SKILL.md) | サブモジュール、MSBuild、テスト実行、翻訳スクリプト、CI 依存同期 |
| ユニットテスト設計・作成 | [doc/dev/TESTING.md](./doc/dev/TESTING.md) | 1クラス1ファイル、全ブランチ、AAA 分離、無意味テスト禁止 |
| コードレビュー | [doc/dev/CODE_REVIEW.md](./doc/dev/CODE_REVIEW.md) | レビュー観点チェックリスト、敵対的レビュー手順 |
| DebugApi 仕様・API 呼び出し | [doc/dev/DEBUG_API.md](./doc/dev/DEBUG_API.md) | ポート、必須 3 DLL、HTTP/JSON 制約、エンドポイント一覧 |
| 実機検証ワークフロー | [extreme-roles-debug-api](./.agents/skills/extreme-roles-debug-api/SKILL.md) | 複数クライアント検証、会議・キル防御・アビリティ・リベラル、完了基準 |
| ローカル専用設定（git 管理外） | `.agents/rules/*.local.md` / `.agents/skills/*.local/SKILL.md` | 存在する場合、対象作業で優先参照（`AGENTS.local.md` は自動読込されない） |

