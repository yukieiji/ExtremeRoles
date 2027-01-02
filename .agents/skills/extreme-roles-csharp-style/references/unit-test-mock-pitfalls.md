# ユニットテスト・モックの落とし穴（ヘッドレス IL2CPP 環境）

ユニットテスト作成・修正時に既存モック／API の制約で詰まりやすい箇所をまとめる。基本設計原則は [TESTING.md](../../../../doc/dev/TESTING.md) を参照する。

- **`ConstCombinationRoleManagerBase` 系**: `SetupOptionManager()` 後に `ExtremeRoleManager.CreateCombinationRoleOptions()` が必要。オプション強制変更は `OptionManager.Update` ではなく `option.Selection` を直接更新する。
- **`ExtremeRoleManager.NormalRole`**: `ImmutableDictionary` のためインデクサ代入不可。
- **`VanillaRoleWrapper`**: 生成時は `ExtremeGameModeManager.Create(GameModes.Normal)` が必要。
- **`InnerNet.PlayerId`**: `readonly` フィールド・コンストラクタ NRE があるため boxed `FieldInfo.SetValue` または暗黙変換 helper モックで扱う。
- **`SimpleButton`**: `sealed` のため `Moq` 不可。
- **`MonikaTrashSystem(false)`**: ローカル役職未登録時に NRE が発生するため、テストでは `(true)` 等で初期化する。
- **`RoleManager.GhostRoles` / `IsGhostRole()`**: モック環境で NRE を起こすことがある。
- **`Guesser.Initialize()` / `DarkpointerRole`**: それぞれ `SetupPaletteHelpers()` / `SetupExtremeSystemTypeManagerMock()` が必要。
- **`Il2CppType.Of<Sprite>()` のヘッドレス失敗**: ジェネリックメソッドは `MonoMod.RuntimeDetour.Hook` 不可のため、非ジェネリックな `Il2CppInterop.Runtime.Il2CppType.TypeFromPointerInternal` をフックして `Dispose()` で破棄する。
- **`ExtremeRoles.DebugApi.UnitTest` の `Moq` / 引数制約**: `internal` interface のモックには `InternalsVisibleTo("DynamicProxyGenAssembly2")` が必要。`public` テストメソッド引数に `internal enum` は渡せない（`CS0051`）。
