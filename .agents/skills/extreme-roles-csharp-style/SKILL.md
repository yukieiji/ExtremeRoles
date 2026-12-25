---
name: extreme-roles-csharp-style
description: >-
  ExtremeRoles の C# コーディング規約・設計方針（DI、PatchBody 分離、IL2CPP/Harmony 注意点、ログ規約）および
  ユニットテスト/モック作成の定石。C# コードの実装・リファクタリング・レビュー・ユニットテスト作成を行うときに使用する。
---

# ExtremeRoles C# コード規約・設計・テスト指針

## 1. 基本原則
- **C# 15 ベースで記述する**: 新規・変更コードは C# 15 を前提にモダンな構文を積極的に使用する。
  - **コレクション式を優先**: 配列・リスト等の初期化や結合では `new[] { ... }` / `new List<T> { ... }` / `Array.Empty<T>()` よりもコレクション式（`[...]`, スプレッド `..`）を使う（例: `int[] a = [1, 2, 3];`, `List<string> items = [];`, `int[] merged = [..first, ..second];`）。
  - **`union` 等のモダンな言語機能を活用**: 排他的な状態や複数パターンの戻り値・引数などでは、C# 15 の `union` 型や `record`・パターンマッチングなど、意図が明確になる言語機能を活用する。
  - **プロジェクト別の言語バージョン制約**:
    - `ExtremeRoles` / `ExtremeRoles.DebugApi` / `ExtremeRoles.Test` / `ExtremeSkins` / `ExtremeVoiceEngine`（`net6.0`）および `ExtremeRoles.UnitTest` / `ExtremeRoles.DebugApi.UnitTest`（`net10.0`）: `LangVersion: latest`（.NET 11 SDK 環境で C# 15 利用可）。ランタイム / BCL 型サポートが必要な機能はビルド通過を確認した上で使用する。
    - `ExtremeRoles.Analyzers` / `ExtremeRoles.Generator`: `netstandard2.0` + `LangVersion: 12` 固定のため C# 15 固有構文を使用しない。
  - **既存規約との両立**: Allman スタイル、ワンライナー禁止、`UnityEngine.Object` への `is null` / `is not null` / `?.` / `??` 禁止などの規約は C# 15 構文でもそのまま適用する。
- **可読性第一**: 単純でストレートな可読性の高いコードを記述する。
  - **デフォルト引数の禁止**: 予期せぬ値の代入が発生するため、デフォルト引数は基本的に使わない。
  - **非互換・非インクリメンタル**: 可読性を下げるその場しのぎの変更を避け、重複コードをまとめる SOLID 原則を重視する。
- **Null 回避とデフォルト値の活用**: 関数の戻り値等で安易に `null` を使わず、あるべき値やデフォルト値を返す。
- **シンプルな型設計**: 不要な文字列キーや過度なラッパー型を避け、既存のプリミティブ ID（例: `NetworkedPlayerInfo.ClientId` の `int` ベース、衝突時のみ別 `int` 等）を使う。同一ソースから生成する並列リスト（例: `playerIds` と `playerKeys`）は構造体・クラスにまとめる。
- **Allman スタイルの厳守**: 開き波括弧 `{` は必ず改行して配置する。
- **ワンライナー制御構文の絶対禁止**: `if` / `for` / `foreach` を 1 行で記述しない。処理が 1 行でも必ず波括弧と改行を使う。
- **警告ゼロ維持**: ビルド警告は放置せず解消する。
- **改行コード**: C# ファイルは CRLF で統一する（`.editorconfig` 準拠）。

```csharp
// ✕ BAD: ワンライナーif/forおよびAllmanスタイル不遵守
if (condition) return;
if (a is null) { DoSomething(); }
for (int i = 0; i < count; i++) Process(i);

// ◯ GOOD: 常に改行しAllmanスタイルで記述
if (condition)
{
    return;
}

if (a is not null)
{
    DoSomething();
}

for (int i = 0; i < count; i++)
{
    Process(i);
}
```

## 2. アクセサビリティ & 変数
- 変数スコープは可能な限り狭く保持する（`private` ファースト）。
- 不必要な再代入を防ぐため `readonly` や Get 専用プロパティを積極的に使う（`private readonly`, `public Git Git { get; }`）。
  - **`public` の `set` プロパティは使用禁止**。必要な場合はユーザーに許可を取る。
- コレクションの公開や受け渡しには `IReadOnlyList<T>` や `IReadOnlyDictionary<TKey, TValue>` を使用する。

## 3. クラス設計 & DI
- クラスは原則 `sealed` を付与し、継承よりも委譲（Composition）を優先する。
- インスタンス変数を保持しないクラスは `static` クラス化する。
- **DI 徹底 & `*PatchBody` 分離**:
  - `ExtremeRoles` 本体・`ExtremeRoles.DebugApi` 等のプラグインは、シングルトン静的コーディネータや Patch クラス直書きを避け、`IServiceProvider`（`ExtremeRolesPlugin.Service.cs` 等）にハンドラ・`*PatchBody`・ロガーを登録してユニットテスト可能にする。
  - 役職実装は Patch 側を変更せず `Role` / `AbilityHandler` / `StatusModel` の分割構造で完結させる（`doc/dev/role/01_overview.md` 参照）。
- **既存仕様・同根箇所の確認**:
  - 役職固有のバグ修正時は類似役職にも同根の不具合がないか確認する（例: `Blackmailer` / `Monika` の挙手アイコン、`Itako` / `Imitater` の主役職復元）。
  - ランダム性を損なうヒューリスティックな候補並び替えや、他機能と競合する変更を独断で入れない。

## 4. 型 & Null 許容性 & ループ
- 組み込み型（`int`, `string` 等）は明示的な型名を使用し、`var` は右辺から型が確実に判明する場合のみ使用する。
- `#nullable enable` を使用し、Null の可能性がある変数には `?` を付与して必ず Null チェックを行う。
- 辞書ループは `KeyValuePair` を避け、`foreach (var (key, value) in dict)` のタプル分解を使う。
- `IEnumerable` は素直に `foreach` で回す。

## 5. Unity / IL2CPP / Harmony 特有のルール
- **Unity オブジェクトの Null チェック**: `UnityEngine.Object` 継承クラスは算術比較演算子（`!= null`, `== null`）のみ使用する。`?.`, `??`, `is null`, `is not null`, `is Object` は正常動作しないため絶対に使用しない。

```csharp
// ✕ BAD: Unityオブジェクトへの is / ?. / ?? / is null の使用
if (mono is not null) { }
if (mono is null) { }
mono?.DoSomething();
var obj = mono ?? fallback;

// ◯ GOOD: 算術比較演算子を使用
if (mono != null)
{
    mono.DoSomething();
}
```

- **`GetComponent` → `TryGetComponent`**: `UNT0026` 回避のため `TryGetComponent` を使用する。
- **HarmonyPatch 引数の `Action`**: `using System;` 下で IL2CPP メソッド引数に `System.Action` を書くとパッチ解決に失敗し SafeMode 起動する。`Il2CppSystem.Action` を使用すること。
- **透過処理・ライフサイクル**:
  - `PlayerMaterial.SetColors` で透明化する場合など、既存慣例（`color.a = 0.0f` 等）と呼び出し先実装を確認してから使う。
  - `UnityEngine.Object` 破棄やミニゲーム強制クローズ経路（`Hide()` が呼ばれない経路の `OnDestroy()` 等）に注意する。
- **コルーチン時間計測**: `elapsed += Time.deltaTime` を使うコルーチンで `yield return null` を `WaitForSeconds` に置き換えない（更新タイミングが崩れるため、離散化は計算側で行う）。
- **ログ規約**: デバッグ系プラグイン・遷移処理は追跡可能なログを残す。BepInEx ロガー使用時はメッセージに `[Plugin名]` プレフィックスを重ねない。
- **Analyzers**: `ExtremeRoles.DebugApi` の `MonoBehaviour` 等で `ExtremeRoles.Analyzers` の `ERA001`/`ERA002` が出る場合、`#pragma warning disable ERA001, ERA002` が必要か確認する。

## 6. RPC およびネットワーク同期
- **RPC は最小限に**: 共有の必要性を十分に吟味し、データはスリムに保つ。計算は受信側ではなく送信側（事前）で済ませる。
- **位置情報の扱い**: Among Us は非同期なため、位置情報は送信前にローカルで計算を完了させておく。
- **`IsDirty` は原則 `true` にしない**:
  - 高コストなシリアライズ・デシリアライズが発生するため、「全ユーザーの状態を完全に一致させる必要性」がある場合以外は設定しない。
  - `UpdateSystem` で自動シンクロされるため、ホスト等の個別処理により不整合が生じる場合のみ使用する。

## 7. 命名規則
- **クラス / レコード / 構造体 / 列挙型**: PascalCase（`UserManager`, `PaymentProcessor`）
- **インターフェース**: `I` から始まる PascalCase（`IRole`, `IMeetingHud`）
- **public / protected メンバー（プロパティ / メソッド / フィールド）**: PascalCase（`RoleManager`, `CalculateTotal()`）
- **private メンバー（フィールド / メソッド）**: camelCase（`gameResult`, `computeResult()`）
  - テストファイル内の private helper メソッドも camelCase に揃える。

## 8. 名前空間 & using ディレクティブ
- 名前空間はファイルスコープ名前空間を使用する（`namespace MyMod.Collection;`）。
- `using` ディレクティブは以下のグループ順かつ各グループ内アルファベット順で記述する:
  1. .NET 標準ライブラリ（`System.*`）
  2. 外部ライブラリ / DLL（`InnerNet` 等）
  3. 自身のライブラリ / Mod モジュール（`ExtremeRoles.*`）
- エイリアス定義は `using` と `namespace` 宣言の間に配置する。

## 9. ユニットテスト・モックの定石（`doc/dev/TESTING.md` 補足）
テスト設計の基本原則は [TESTING.md](../../../doc/dev/TESTING.md) を厳守する（1 クラス 1 ファイル、全ブランチ網羅、Arrange / Act / Assert の完全分離、Assert 内でのメソッド呼び出し禁止、1 テスト複数 Act 禁止、テスト内 `if` 分岐回避）。

- **static モック状態の復元必須**: テストコンストラクタ等で `Mock*Helper.Instance`（例: `MockPlayerControlget_LocalPlayerHelper.Instance`）や `PlayerControl.LocalPlayer.PlayerId` 等を上書き・変更した場合、必ず退避して `Dispose()` で復元する（テスト間汚染による CI 失敗防止）。
- **既存モック/API の落とし穴**:
  - `ConstCombinationRoleManagerBase` 系: `SetupOptionManager()` 後に `ExtremeRoleManager.CreateCombinationRoleOptions()` が必要。オプション強制変更は `OptionManager.Update` ではなく `option.Selection` を直接更新。
  - `ExtremeRoleManager.NormalRole` は `ImmutableDictionary`（インデクサ代入不可）。
  - `VanillaRoleWrapper` 生成時は `ExtremeGameModeManager.Create(GameModes.Normal)` が必要。
  - `InnerNet.PlayerId` は `readonly` フィールド・ctor NRE があるため boxed `FieldInfo.SetValue` または暗黙変換 helper モックで扱う。
  - `SimpleButton` は `sealed` で `Moq` 不可。
  - `MonikaTrashSystem(false)` はローカル役職未登録時に NRE（テストでは `(true)` 等で初期化）。
  - `RoleManager.GhostRoles` / `IsGhostRole()` はモック環境で NRE を起こすことがある。
  - `Guesser.Initialize()` は `SetupPaletteHelpers()`、`DarkpointerRole` は `SetupExtremeSystemTypeManagerMock()` が必要。
  - ヘッドレス環境で `Il2CppType.Of<Sprite>()` が失敗する場合、ジェネリックメソッドは `MonoMod.RuntimeDetour.Hook` 不可なため、非ジェネリックな `Il2CppInterop.Runtime.Il2CppType.TypeFromPointerInternal` をフックして `Dispose()` で破棄する。
  - `ExtremeRoles.DebugApi.UnitTest` 等で `Moq` が `internal` interface を扱うには `InternalsVisibleTo("DynamicProxyGenAssembly2")` が必要。`public` テストメソッド引数に `internal enum` は渡せない（`CS0051`）。
