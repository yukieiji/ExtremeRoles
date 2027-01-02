# 翻訳の設定

役職名や説明文を表示するために、リソースファイル (`.resx`) にテキストを追加します。

## 翻訳ファイルの場所

翻訳データは `ExtremeRoles/Translation/resx/` 配下にカテゴリ別・言語別に配置されています。

- ベース（日本語）: `Crewmate.resx`, `Impostor.resx`, `Combination.resx`, `Neutral.resx`, `Liberal.resx`, `GhostCrewmate.resx`, `GhostImpostor.resx`, `GhostNeutral.resx`, `IntegrateOption.resx`, `Text.resx`, `WebUI.resx`
- 各言語: `<カテゴリ>.<言語コード>.resx`（例: `Crewmate.en-US.resx`, `Crewmate.zh-Hans.resx`, `Crewmate.zh-Hant.resx`, `Crewmate.fr-FR.resx`。`Text.*.resx` は多言語対応あり）

※ ビルド時に `ExtremeRoles.Generator`（`TranslationGenerator`）がベース日本語および各言語の `.resx` から `TranslationRawData` をソース生成します。

## 翻訳方法（ResX Manager）

本プロジェクトでは、翻訳管理に **ResX Manager** を使用することを推奨しています。

1.  **ResX Manager** を[こちら](https://github.com/dotnet/ResXResourceManager/releases/latest)からダウンロード・インストールします。
2.  クローンしたリポジトリのルートディレクトリを指定して開きます。
3.  一覧形式で各言語の翻訳を入力・管理できます。

## 基本的なキー

役職を追加する際は、最低限以下のキーを各言語ファイルに追加する必要があります。

- **`{ExtremeRoleId}`**: 役職名（例：`MyRole`）
- **`{ExtremeRoleId}FullDescription`**: 役職の詳細な説明（設定画面などで表示）
- **`{ExtremeRoleId}IntroDescription`**: ゲーム開始時の役職紹介画面で表示される説明
- **`{ExtremeRoleId}ShortDescription`**: ゲーム中に画面上部に表示される短い指示や説明（`SingleRoleBase.GetImportantText` が参照）

日本語向けのキーは`scripts/translation/add_role_translation_keys.py {role_id}`を使用して自動生成することができます（`CreateAbilityCountOption` 等が暗黙生成する `*AbilityCoolTime` / `*AbilityActiveTime` / `*AbilityCount` は取りこぼす場合があるため、必要に応じてロビーの `GET /exr/option/csv/` 出力で補完してください）。
キーの一括追加は`scripts/translation/translation_keys_adder.py`を使用すると楽です。
役職の翻訳キー追加漏れや `Tr.GetString` の参照漏れ・空白・重複は`uv run scripts/translation/search_lock_translations.py`で確認できます。

## 注意事項

- 特殊文字（`<`, `>`, `&` など）を直接リソースファイルに入力する場合は、エスケープ（`&lt;`, `&gt;`, `&amp;`）が必要です（ResX Managerを使用する場合は自動で処理されます）。
- 改行を入れたい場合は `\n` を使用します。
