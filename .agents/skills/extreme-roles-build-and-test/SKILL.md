---
name: extreme-roles-build-and-test
description: ExtremeRoles のサブモジュール初期化、MSBuild ビルド、インストーラー事前ビルド、run_tests によるユニットテスト実行、翻訳スクリプト・Python CI チェック・ブランチ運用の手順。ビルド・テスト・翻訳・CI 修正を行うときに使用する。
---
# ExtremeRoles ビルド・テスト・翻訳・CI 手順

## 1. MOD ビルド手順（Windows / Visual Studio）
1. **サブモジュール初期化**（worktree 等で `UnityAsset` が空の場合）:
   ```powershell
   git submodule update --init --recursive
   ```
2. **MSBuild の検出**: `vswhere` または Visual Studio インストール先の `MSBuild.exe` を使用する。
   ```powershell
   $msbuild = & "${env:ProgramFiles(x86)}\Microsoft Visual Studio\Installer\vswhere.exe" -latest -requires Microsoft.Component.MSBuild -find MSBuild\**\Bin\MSBuild.exe | Select-Object -First 1
   ```
3. **インストーラー事前ビルド**（`ExtremeRoles.csproj` が埋め込みリソースとして参照）:
   - `/p:SolutionDir` を必ず指定する（未指定だと不要な `ExtremeBepInExInstaller/ExtremeRoles/` が生成される）。
   ```powershell
   & $msbuild ExtremeBepInExInstaller\ExtremeBepInExInstaller.vcxproj /p:Configuration=Debug /p:Platform=Win32 "/p:SolutionDir=<RepoRoot>\\"
   Copy-Item "ExtremeBepInExInstaller\Debug\ExtremeBepInExInstaller.exe" "ExtremeRoles\Resources\Installer\ExtremeBepInExInstaller.exe" -Force
   ```
4. **MOD ビルド**:
   - `BepInEx.IL2CPP.MSBuild` 使用のため `dotnet build` ではなく `MSBuild.exe` を使用し、`/p:SolutionDir="<RepoRoot>\\"` を指定する。
   ```powershell
   & $msbuild ExtremeRoles.DebugApi\ExtremeRoles.DebugApi.csproj /t:Build /p:Configuration=Debug "/p:SolutionDir=<RepoRoot>\\"
   ```
   - `$(AmongUs)` が設定されている場合、ビルド後に `$(AmongUs)/BepInEx/plugins/` へ自動コピー（可能ならシンボリックリンク）される。別インスタンス検証時は競合・上書きに注意する。
   - **生成物確認**: `TranslationGenerator` 等のソース生成結果を疑う場合は `PEReader` + `MetadataReader` で生成 DLL 内 `TranslationRawData` 等の中身（IL サイズなど）を検査する。
   - **アセット残留注意**: PreBuild は `robocopy UnityAsset\ExtremeRoles ExtremeRoles\Resources /XO` を実行するため、`UnityAsset` 側で削除・リネームした `.asset` が `ExtremeRoles\Resources\` に残り続けることがある。

## 2. ユニットテスト実行（[TESTING.md](../../../doc/dev/TESTING.md) 準拠）
- `ExtremeRoles.UnitTest`（モック生成必須）と `ExtremeRoles.DebugApi.UnitTest`（モック不要）の 2 プロジェクトがある（`ExtremeRoles.Test` はゲーム内スモーク/アセットテスト用）。
- 引数なしのフル実行で両プロジェクトを順番に実行する。
  ```powershell
  # Windows フル実行
  pwsh -File run_tests.ps1

  # Windows 絞り込み実行（ExtremeRoles.UnitTest）
  pwsh -File run_tests.ps1 -- --filter-class "ExtremeRoles.UnitTest.Path.To.TargetTests"

  # ExtremeRoles.DebugApi.UnitTest 単体実行
  pwsh -File run_tests.ps1 -- --filter-class "ExtremeRoles.DebugApi.UnitTest.*"
  ```
  ```bash
  # Linux フル実行
  bash ./run_tests.sh

  # Linux 絞り込み実行（ExtremeRoles.UnitTest）
  bash ./run_tests.sh -- --filter-class "ExtremeRoles.UnitTest.Path.To.TargetTests"

  # ExtremeRoles.DebugApi.UnitTest 単体実行（モック生成スキップ可）
  dotnet test --project ExtremeRoles.DebugApi.UnitTest/ExtremeRoles.DebugApi.UnitTest.csproj
  ```
- **高速再実行（本番コード無変更時のみ）**: モック対象の本番コードを変更していない場合に限り、`dotnet test --project ExtremeRoles.UnitTest/ExtremeRoles.UnitTest.csproj --no-build -- --filter-class "*TargetTests*"` でテストのみ再実行できる。
- **CI 落ち防止**: static 状態汚染で他テストが落ちることがあるため、絞り込み実行だけで完了とせずフルスイートで確認する。
- **新規プロジェクト追加時の確認**: `.editorconfig` が `<EditorConfigFiles Remove="..\.editorconfig" />` で意図せず無効化されていないか、`ExtremeRoles.sln` のビルド構成マッピングが入っているか確認する。

## 3. Python・翻訳・CI チェック
- **Python コマンド（`scripts/` または Python 依存変更時のみ実行）**: `uv` 経由で実行する。
  ```bash
  uv run pytest scripts/tests
  uv run ruff check scripts
  uv run ty check --extra-search-path scripts/translation scripts/translation
  ```
- **CI 依存同期**: `.github/workflows/autoBuildAndTransCheck.yml` は `pip install -r requirements.txt` を使う。Python 依存追加時は `pyproject.toml` / `uv.lock` に加えて **`requirements.txt` も必ず更新**する。
- **翻訳リソース・スクリプト**: ファイル構成・キー規則の正本は [98_translation.md](../../../doc/dev/role/98_translation.md)。
  - 翻訳キーチェック: `uv run scripts/translation/search_lock_translations.py`
  - 役職キー生成: `scripts/translation/add_role_translation_keys.py`（`CreateAbilityCountOption` 等が暗黙生成する `*AbilityCoolTime` / `*AbilityActiveTime` / `*AbilityCount` は取りこぼすことがあるため、`GET /exr/option/csv/` の実出力で補完する）。
  - レポート生成: `uv run scripts/translation/create_trans_data_report.py "<build_result_label>"`（第 1 引数はラベル文字列。出力先は `.github/workflows/comment.md` 固定）。
  - 役職オプションの識別プレフィックス（例: 「ファム:」「ホセ:」）や他役職との用語重複、日英 `.resx` 双方の更新漏れに注意する。

## 4. アセットロード回帰テスト
- `IRoleMeetingButtonAbility` 等を実装する役職は `"ButtonIcon"` とは別に `"MeetingButtonIcon"` を読み込む場合がある。`*AssetLoadRunner` では両方を検証する。
- `UnityObjectLoader.LoadSpriteFromResources` のキャッシュキーは `$"{path}{pixelsPerUnit}"`（既定 `115`）。
- 実機実行は `POST /debug/test/run/`（[DEBUG_API.md](../../../doc/dev/DEBUG_API.md)・[extreme-roles-debug-api](../extreme-roles-debug-api/SKILL.md) 参照）。

## 5. Git ブランチ・環境差の注意点
- **ブランチ差**: `develop/hotfix` と `develop/next-release` はリファクタ有無で構造が異なる箇所があるため、機械的に cherry-pick せず差分を確認して反映する。
- **rebase**: `git rebase --continue` でエディタ待ちが失敗する場合は `git commit --no-edit && git rebase --continue` を使用する。
- **ツール不在・サンドボックス制限時のフォールバック**:
  - `rg` / `gh` が未導入の環境では `git grep`（`-A` 等はパターンの前に置く）および GitHub REST API（`Invoke-RestMethod` 等）で代替する。
  - PowerShell では予約変数 `$pid` を上書きせず、`Select-String` の再帰検索は `Get-ChildItem -Recurse | Select-String` を使う。
  - サンドボックス制約で `MSBuild.exe`・`dotnet`・`.git` 書込・`localhost` HTTP・`Among Us.exe` 起動が失敗した場合は、ハーネスが提供するサンドボックス外実行手段で該当コマンド単体を再実行する。
