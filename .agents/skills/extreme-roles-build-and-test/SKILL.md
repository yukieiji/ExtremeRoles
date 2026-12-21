---
name: extreme-roles-build-and-test
description: >-
  ExtremeRoles のサブモジュール初期化、MSBuild ビルド、インストーラー事前ビルド、run_tests.ps1 によるユニットテスト実行、
  アセット/翻訳スクリプト・Python CI チェック・ブランチ運用の手順。ビルド・テスト・翻訳・CI 修正を行うときに使用する。
---

# ExtremeRoles ビルド・テスト・翻訳・CI 手順

## 1. MOD ビルド手順
1. **サブモジュール初期化**（worktree 等で `UnityAsset` が空の場合）:
   ```powershell
   git submodule update --init --recursive
   ```
2. **インストーラー事前ビルド**（`ExtremeRoles.csproj` が埋め込みリソースとして参照）:
   - `/p:SolutionDir` を必ず指定する（未指定だと不要な `ExtremeBepInExInstaller/ExtremeRoles/` が生成される）。
   ```powershell
   & "C:\Program Files\Microsoft Visual Studio\18\Community\MSBuild\Current\Bin\MSBuild.exe" ExtremeBepInExInstaller\ExtremeBepInExInstaller.vcxproj /p:Configuration=Debug /p:Platform=Win32 "/p:SolutionDir=<RepoRoot>\\"
   Copy-Item "ExtremeBepInExInstaller\Debug\ExtremeBepInExInstaller.exe" "ExtremeRoles\Resources\Installer\ExtremeBepInExInstaller.exe" -Force
   ```
3. **MOD ビルド**:
   - `BepInEx.IL2CPP.MSBuild` 使用のため `dotnet build` ではなく Visual Studio の `MSBuild.exe` を使用し、`/p:SolutionDir="<RepoRoot>\\"` を指定する。
   ```powershell
   & "C:\Program Files\Microsoft Visual Studio\18\Community\MSBuild\Current\Bin\MSBuild.exe" ExtremeRoles.DebugApi\ExtremeRoles.DebugApi.csproj /t:Build /p:Configuration=Debug "/p:SolutionDir=<RepoRoot>\\"
   ```
   - `ExtremeRoles.csproj` / `ExtremeRoles.DebugApi.csproj` は `$(AmongUs)` が設定されている場合、ビルド後に `$(AmongUs)/BepInEx/plugins/` へ自動コピー（可能ならシンボリックリンク）する。別インスタンス検証時は競合・上書きに注意する。
   - **DLL 埋め込み生成物の確認**: `TranslationGenerator` などのソース生成結果を疑う場合はビルド成功だけで判断せず、`PEReader` + `MetadataReader` で生成 DLL 内 `TranslationRawData` 等の中身（IL サイズなど）を検査する。
   - **アセット残留注意**: `ExtremeRoles.csproj` の PreBuild は `robocopy UnityAsset\ExtremeRoles ExtremeRoles\Resources /XO` を実行するため、`UnityAsset` 側で削除・リネームした `.asset` が `ExtremeRoles\Resources\` に残り続けることがある。

## 2. ユニットテスト実行（`doc/dev/TESTING.md` 準拠）
- 単体テストプロジェクトは `ExtremeRoles.UnitTest/`（`ExtremeRoles.Test/` はゲーム内スモーク/アセットテスト用）。
- **`dotnet test` 単体実行は不可**。必ず `run_tests.ps1` / `run_tests.sh` を使用する。
  ```powershell
  # 開発中の絞り込み実行
  pwsh -File run_tests.ps1 --filter-class "ExtremeRoles.UnitTest.Path.To.TargetTests"

  # フル実行（push 前・CI 落ち防止に必須）
  pwsh -File run_tests.ps1
  ```
- **高速再実行（本番コード無変更時のみ）**: モック対象の本番コードを変更していない場合のみ、`dotnet test --project ExtremeRoles.UnitTest\ExtremeRoles.UnitTest.csproj --no-build --filter-class "*TargetTests*"` でテストのみ再実行できる。
- **CI 落ち防止**: static 状態汚染で他テストが落ちる事例があるため、`--filter-class` の通過だけでコミット/push せず、フルスイートで実行対象 DLL と既存失敗との差分を確認する。
- **新規プロジェクト/テスト追加時の確認**: `.editorconfig` が `<EditorConfigFiles Remove="..\.editorconfig" />` で無効化されていないか、`ExtremeRoles.sln` のビルド構成マッピング（`Debug|Any CPU.Build.0` 等）が入っているか確認する。
- **サンドボックス制限**: Windows サンドボックス内で `MSBuild.exe`（`MSB4237`）・`dotnet` / `run_tests.ps1`（レジストリ `SecurityException`）・`.git` 書込・`localhost` HTTP・`Among Us.exe` 起動が失敗した場合は、そのコマンド単体を `BypassSandbox: true` で再実行する。

## 3. Python・翻訳・CI チェック
- **Python コマンド**: `pytest` 直実行ではなく `uv` 経由で実行する。
  ```powershell
  uv run pytest scripts/tests
  uv run ruff check scripts
  uv run ty check --extra-search-path scripts/translation scripts/translation
  ```
- **CI 依存同期**: `.github/workflows/autoBuildAndTransCheck.yml`（`CheckTransData`）は `pip install -r requirements.txt` を使う。Python 依存を追加したら `pyproject.toml` / `uv.lock` だけでなく **`requirements.txt` も必ず更新**する。
- **翻訳リソース（`.resx`）とスクリプトの注意点**:
  - 実ファイルは `ExtremeRoles/Translation/resx/` 配下のベース日本語（`Crewmate.resx`, `Impostor.resx`, `Liberal.resx`, `Text.resx` 等）と各言語ファイル（`*.en-US.resx` 等）。
  - 翻訳キーチェック: `uv run scripts/translation/search_lock_translations.py`
  - 役職キー生成: `scripts/translation/add_role_translation_keys.py`（`CreateAbilityCountOption` 等が暗黙生成する `*AbilityCoolTime` / `*AbilityActiveTime` / `*AbilityCount` は取りこぼすことがあるため、ロビー起動して `GET /exr/option/csv/` の実出力で補完する）。
  - レポート生成: `uv run scripts/translation/create_trans_data_report.py "<build_result_label>"`（第 1 引数は出力先パスではなくラベル文字列。出力先は `.github/workflows/comment.md` 固定）。
  - 役職オプションの識別プレフィックス（例: 「ファム:」「ホセ:」）や他役職との用語重複回避、日英 `.resx` 双方の更新漏れに注意する。

## 4. アセットロード回帰テスト
- `IRoleMeetingButtonAbility` 等を実装する役職は `"ButtonIcon"` とは別に `"MeetingButtonIcon"` を読み込む場合がある。`*AssetLoadRunner` では両方を検証する。
- `UnityObjectLoader.LoadSpriteFromResources` のキャッシュキーは `$"{path}{pixelsPerUnit}"`（既定 `115`）。
- 実機での実行は `POST /debug/test/run/`（詳細は `doc/dev/DEBUG_API.md` および `extreme-roles-debug-api` スキル参照）。

## 5. Git ブランチ・Windows 環境の注意点
- **ブランチ差の意識**: `develop/hotfix` と `develop/next-release` はリファクタ有無でコード構造（クラス名等）が異なる箇所があるため、機械的に cherry-pick せず差分を確認して反映する。
- **未追跡ファイル保護**: 無関係な未追跡ファイルを巻き込むため `git add -A` は禁止し、明示パスでステージングする。
- **CLI 不在**: `rg`・`gh` は未インストールのため、`git grep`（`-A` 等はパターンの前に置く）および GitHub REST API（`Invoke-RestMethod` 等）で代替する。
- **PowerShell 注意**: 予約変数 `$pid` は上書き不可。`Select-String -Path "dir\**\*.cs"` は再帰しないため `Get-ChildItem -Recurse | Select-String` を使う。
- **rebase**: `git rebase --continue` でエディタ待ちが失敗する場合は `git commit --no-edit; git rebase --continue` を使用する。
