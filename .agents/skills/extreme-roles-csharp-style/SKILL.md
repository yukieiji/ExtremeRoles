---
name: extreme-roles-csharp-style
description: ExtremeRoles の C# コーディング規約・設計方針（C# 15、DI、PatchBody 分離、IL2CPP/Harmony 注意点、RPC、命名）およびユニットテスト定石。C# コードの実装・リファクタリング・レビュー・テスト作成時に使用する。
---
# ExtremeRoles C# コード規約・設計指針

## 1. 基本原則
- **C# 15 ベースで記述する**: 新規・変更コードは C# 15 を前提にモダンな構文を積極的に使用する。
	- コレクション式を優先する（例: `int[] a = [1, 2, 3];`, `List<string> items = [];`, `int[] merged = [..first, ..second];`）。
	- 排他的な状態や複数パターンの戻り値・引数では `union` 型や `record`・パターンマッチングなど意図が明確になる言語機能を活用する。
	- **プロジェクト・CI 制約**:
		- `ExtremeRoles` / `ExtremeRoles.DebugApi` / `ExtremeRoles.Test` / `ExtremeSkins` / `ExtremeVoiceEngine`（`net6.0`）および `ExtremeRoles.UnitTest` / `ExtremeRoles.DebugApi.UnitTest`（`net10.0`）は `LangVersion: latest`。ランタイム / BCL 型サポートが必要な機能は対象 TFM でビルド通過を確認して使用する。
		- CI（`.github/workflows/autoBuildAndTransCheck.yml`）は現状 `dotnet-version: 10.x` のため、SDK の Roslyn バージョン差により C# 15 固有構文が CI で失敗する場合がある（CI の .NET 11 SDK 更新まで注意）。
		- `ExtremeRoles.Analyzers` / `ExtremeRoles.Generator` は `netstandard2.0` + `LangVersion: 12` 固定のため C# 15 固有構文を使用しない。
- **可読性・設計原則**:
	- デフォルト引数は基本的に使わない。
	- 戻り値等で安易に `null` を使わず、あるべき値やデフォルト値を返す。
	- 不要な文字列キーや過度なラッパー型を避け、既存のプリミティブ ID（例: `NetworkedPlayerInfo.ClientId` の `int` ベース）を使う。同一ソースから生成する並列リストは構造体・クラスにまとめる。
	- 重複コードをまとめ、非互換・非インクリメンタルであっても可読性を損なうその場しのぎの変更を避ける。
- **書式・警告ゼロ**:
	- Allman スタイル厳守、ワンライナー `if` / `for` / `foreach` 禁止（1 行処理でも波括弧と改行）。
	- インデントはタブ（`.editorconfig` の `indent_style = tab`）。改行コードは編集対象ファイルと `.gitattributes`（`* text=auto`）に従う。
	- ビルド警告は放置せず解消する。

```csharp
// ✕ BAD: ワンライナーif/for・Allman不遵守
if (condition) return;
for (int i = 0; i < count; i++) Process(i);

// ◯ GOOD: タブインデント・改行・Allmanスタイル
if (condition)
{
	return;
}

for (int i = 0; i < count; i++)
{
	Process(i);
}
```

## 2. アクセサビリティ & 変数
- 変数スコープは可能な限り狭く保持する（`private` ファースト）。
- 不必要な再代入を防ぐため `readonly` や Get 専用プロパティを積極的に使う（`private readonly`, `public Git Git { get; }`）。
- **`public set` は原則禁止**（`private set` / `init` / コンストラクタ / 明示的な状態更新メソッドを使用）。
	- 例外: 既存フレームワークのインターフェース契約（`IRoleAutoBuildAbility.Button` 等）およびシリアライズ用 DTO。
	- `StatusModel` も新規実装では `internal set` または状態更新メソッドを優先する。
- コレクションの公開・受け渡しには `IReadOnlyList<T>` / `IReadOnlyDictionary<TKey, TValue>` を使用する。

## 3. クラス設計 & DI
- クラスは原則 `sealed` を付与し、継承よりも委譲（Composition）を優先する。インスタンス変数を保持しないクラスは `static` クラス化する。
- **DI 徹底 & `*PatchBody` 分離**: シングルトン静的コーディネータや Patch クラス直書きを避け、`IServiceProvider`（`ExtremeRolesPlugin.Service.cs` 等）にハンドラ・`*PatchBody`・ロガーを登録してユニットテスト可能にする。
- 役職実装は Patch 側を変更せず `Role` / `AbilityHandler` / `StatusModel` / `Visual` の分割構造で完結させる（[01_overview.md](../../../doc/dev/role/01_overview.md) 参照）。
- 役職固有のバグ修正時は類似役職にも同根の不具合がないか確認する（例: `Blackmailer` / `Monika` の挙手アイコン、`Itako` / `Imitater` の主役職復元）。

## 4. 型 & Null 許容性 & ループ
- 組み込み型（`int`, `string` 等）は明示的な型名を使用し、`var` は右辺から型が確実に判明する場合のみ使用する。
- `#nullable enable` を使用し、Null の可能性がある変数には `?` を付与してチェックする。
- 辞書ループは `foreach (var (key, value) in dict)` のタプル分解を使う。

## 5. Unity / IL2CPP / Harmony 特有のルール
- **Unity オブジェクトの Null チェック**: `UnityEngine.Object` 継承クラスは `!= null` / `== null` のみ使用する（`?.`, `??`, `is null`, `is not null`, `is Object` 禁止）。
- **`GetComponent` → `TryGetComponent`**: `UNT0026` 回避のため `TryGetComponent` を使用する。
- **HarmonyPatch 引数の `Action`**: `using System;` 下で IL2CPP メソッド引数に `System.Action` を書くとパッチ解決に失敗し SafeMode 起動する。`Il2CppSystem.Action` を使用すること。
- **透過・ライフサイクル**: `PlayerMaterial.SetColors` の透明化は呼び出し先実装と既存慣例（`color.a = 0.0f` 等）を確認する。`Hide()` が呼ばれないミニゲーム強制クローズ経路の `OnDestroy()` 等にも注意する。
- **コルーチン時間計測**: `elapsed += Time.deltaTime` を使うコルーチンで `yield return null` を `WaitForSeconds` に置き換えない。
- **ログ規約**: BepInEx ロガー使用時はメッセージに `[Plugin名]` プレフィックスを重ねない。
- **Analyzers**: `ExtremeRoles.DebugApi` の `MonoBehaviour` 等で `ERA001` / `ERA002` が出る場合、`#pragma warning disable ERA001, ERA002` の要否を確認する。

## 6. RPC およびネットワーク同期
- RPC は最小限に抑え、計算は受信側ではなく送信側（事前）で済ませる。位置情報も送信前にローカルで計算する。
- **`IsDirty` は原則 `true` にしない**: 全ユーザーの状態を完全に一致させる必要性がある場合以外は設定しない（`UpdateSystem` の自動シンクロで賄い、ホスト等の個別処理で不整合が生じる場合のみ使用）。

## 7. 命名・名前空間・`using`
- 型: PascalCase / インターフェース: `I` + PascalCase / `public`・`protected` メンバー: PascalCase / `private` メンバー（テスト内 private helper 含む）: camelCase。
- 名前空間はファイルスコープ名前空間（`namespace MyMod.Collection;`）を使用する。
- `using` はグループ順（1. `System.*` / 2. 外部ライブラリ・DLL / 3. 自プロジェクト `ExtremeRoles.*`）・各グループ内アルファベット順。エイリアスは `using` と `namespace` の間に配置する。

## 8. ユニットテスト・モック定石
テスト設計原則は [TESTING.md](../../../doc/dev/TESTING.md) を正本とする。
- **static モック状態の復元必須**: `Mock*Helper.Instance` や `PlayerControl.LocalPlayer.PlayerId` 等を上書きした場合は退避して `Dispose()` で必ず復元する。
- 個別役職・ヘッドレス IL2CPP 環境のモック落とし穴は [unit-test-mock-pitfalls.md](./references/unit-test-mock-pitfalls.md) を参照する。
