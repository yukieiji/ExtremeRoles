## 応答・コミュニケーション規則
- **敬語・前置き・挨拶の禁止**: 簡潔な事実報告と選択肢・確認の提示のみを行うこと。

## 開発ルール
1. **必ずドキュメントを参照しそれに従って実装を行うこと**:
   - [doc/dev](./doc/dev) 配下に開発時の注意事項や開発方法が記載されているため必ず参照する。
     - [doc/dev/role](./doc/dev/role) : 役職実装時のガイドライン
     - [doc/dev/TESTING.md](./doc/dev/TESTING.md) : テストガイドライン（厳守）
     - [doc/dev/CODE_REVIEW.md](./doc/dev/CODE_REVIEW.md) : コードレビューガイドライン
     - [doc/dev/DEBUG_API.md](./doc/dev/DEBUG_API.md) : DebugApi の仕様・利用ガイド（既存 `/au/...`・`/exr/...` API と併用すること）
2. **コードレビュー必須**:
   - コードを変更した場合は必ずコードレビューを行うこと。
   - [doc/dev/CODE_REVIEW.md](./doc/dev/CODE_REVIEW.md) に従い、敵対的レビュー時は上位モデル使用の可否をユーザーに確認する。セルフレビューのみで「敵対的レビュー完了」と報告しない。
3. **既存設計の尊重・根拠確認**:
   - 既存の設計意図（演出曲線・振幅、オプション名の識別プレフィックス、偽装仕様、陣営制約、ランダム性など）を勝手に削らず、疑問があれば実装前にユーザーへ確認する。
   - 「ビルド成功」「ログエラー 0 件」だけで完了・原因断定せず、実ログ・呼び出しチェーン・状態遷移・生成物・画面表示を確認して根拠を示す。
4. **承認境界・Git 安全**:
   - `/plan` や選択肢提示への相槌だけで実装着手せず、計画更新のみか実装まで進めるか確認境界を守る。
   - 無関係な未追跡ファイルを巻き込むため `git add -A` は禁止し、明示パスでステージングする。
   - コミット・cherry-pick 前に `git branch --show-current` でブランチを確認し、ユーザー指示なしに `push` しない。ユーザーによる並行編集を巻き戻さない。

## スキル参照（詳細手順・規約は Skills へ分離）
タスクに応じて該当スキルを必ず最初に読むこと。

- **C# コード規約・設計・ユニットテスト定石**: [extreme-roles-csharp-style](./.agents/skills/extreme-roles-csharp-style/SKILL.md)
  - C# 実装・リファクタリング・レビュー・テスト作成時に使用（Allman、ワンライナー禁止、`public set` 禁止、Unity Null チェック、RPC/`IsDirty`、DI/`*PatchBody`、テスト間汚染防止など）。
- **ビルド・テスト・翻訳・CI 手順**: [extreme-roles-build-and-test](./.agents/skills/extreme-roles-build-and-test/SKILL.md)
  - サブモジュール初期化、インストーラー事前ビルド、VS `MSBuild.exe` ビルド、`run_tests.ps1` フル実行、翻訳/`requirements.txt`/CI、ブランチ差異確認時に使用。
- **DebugApi 共通規約・実機検証**: [extreme-roles-debug-api](./.agents/skills/extreme-roles-debug-api/SKILL.md)
  - ポート設定（`57700` / Debug 時のみ `EXR_API_PORT`）、API 呼び出し制約、会議・キル防御・アビリティ・リベラル陣営・検証完了基準の確認時に使用。
- **ローカル専用ルール・スキル（git 管理外）**: `.agents/rules/*.local.md` / `.agents/skills/*.local/SKILL.md`
  - 対象作業に対応する `.local` スキルが存在する場合、作業開始前に必ず最初に読むこと（`AGENTS.local.md` は自動読込されない。いずれも `.gitignore` 対象）。
