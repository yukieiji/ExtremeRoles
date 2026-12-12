## 応答・コミュニケーション規則
- **敬語・前置き・挨拶の禁止**: 簡潔な事実報告と選択肢・確認の提示のみを行うこと。

## 開発ルール
1. **必ず絶対にドキュメントを参照しそれに従って実装を行うこと**:
   - 基本的には [doc/dev](./doc/dev)配下に開発時の注意事項や開発方法が記載されているためそれを参考に実装
   - ディレクトリ構造
    - [doc/dev/role](./doc/dev/role) : 役職実装時のガイドライン
    - [doc/dev/TESTING.md](./doc/dev/TESTING.md)　: テストガイドライン、厳守すること。
    - [doc/dev/CODE_REVIEW.md](./doc/dev/CODE_REVIEW.md)　: コードレビューガイドライン
    - [doc/dev/DEBUG_API.md](./doc/dev/DEBUG_API.md) : DebugApi の仕様・利用ガイド（既存 `/au/...`・`/exr/...` API と併用すること）
2. **プロジェクト構成ファイルの変更禁止**:
   - `.sln` ファイルおよび `.csproj` ファイルの変更・編集は固く禁じる。
3. **コードレビュー必須**:
   - コードを変更した場合は必ずコードレビューを行うこと

## ビルド・DebugApi 検証手順
1. **サブモジュール初期化**（worktree 等で `UnityAsset` が空の場合）:
   - `git submodule update --init --recursive`
2. **インストーラー事前ビルド**（`ExtremeRoles.csproj` が埋め込みリソースとして参照）:
   - `MSBuild.exe ExtremeBepInExInstaller\ExtremeBepInExInstaller.vcxproj /p:Configuration=Debug /p:Platform=Win32`
   - 生成物を `ExtremeRoles\Resources\Installer\ExtremeBepInExInstaller.exe` へコピー
3. **MOD ビルド**:
   - `BepInEx.IL2CPP.MSBuild` のため `dotnet build` ではなく Visual Studio の `MSBuild.exe` を使用し、`/p:SolutionDir="<リポジトリルート>\\"` を指定してビルドする。
   - 例: `& "C:\Program Files\Microsoft Visual Studio\18\Community\MSBuild\Current\Bin\MSBuild.exe" ExtremeRoles.DebugApi\ExtremeRoles.DebugApi.csproj /t:Build /p:Configuration=Debug "/p:SolutionDir=<RepoRoot>\\"`
4. **ポート設定・実機検証**:
   - `ApiServer` のベースポートは `57700`。
   - 他インスタンスとポート競合する場合は、**Debug ビルド時のみ**環境変数 `EXR_API_PORT`（例: `$env:EXR_API_PORT = "57701"`）でポートを切り替え可能。
   - テスト用クライアント起動時は `WorkingDirectory` を対象 Among Us フォルダに設定して `Among Us.exe` を起動し、[doc/dev/DEBUG_API.md](./doc/dev/DEBUG_API.md) に従い `/debug/.../` および既存 `/au/...`・`/exr/...` API を併用する。

## コードスタイルガイドライン

### 基本原則
- **可読性第一**: 単純でストレートな可読性の高いコードを記述する。
  - **デフォルト引数の禁止**: 予期せぬ値の代入が発生するのでデフォルト引数は基本的に使わない
  - **非互換・非インクリメンタル**: 可読性が下がるコードになるためインクリメンタルなその場しのぎの変更を行わず、重複しているコードを纏めてるSOLIDの原則を重視すること
- **Null回避とデフォルト値の活用**: 関数の戻り値等で安易に `null` は使わず、あるべき値やデフォルト値になるようにすること（`null` チェック等で可読性が下がる原因になるため）。
- **Allmanスタイルの厳守**: 開き波括弧 `{` は必ず改行して配置する。
- **ワンライナー制御構文の絶対禁止**: `if` 文や `for` 文、`foreach` 文を1行（ワンライナー）で記述することを厳しく禁止する。処理が1行であっても必ず波括弧を用いて改行すること。

#### ワンライナーIf/For禁止コード例
```csharp
// ✕ BAD: ワンライナーif/forおよびAllmanスタイル不遵守の禁止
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

### C# コーディング規則

#### アクセサビリティ & 変数
- 変数スコープは可能な限り狭く保持する（`private` ファースト）。
- 不必要な再代入を防ぐため `readonly` や Get 専用プロパティを積極的に活用する (`private readonly`, `public Git Git { get; }`)。
  - publicのsetプロパティは使用禁止、必要なったらユーザーに許可を取ること
- コレクションの公開や受け渡しには `IReadOnlyList<T>` や `IReadOnlyDictionary<TKey, TValue>` を使用する。

#### クラス設計
- クラスは原則 `sealed` を付与し、継承よりも委譲（Composition）を優先検討する。
- インスタンス変数を保持しないクラスは `static` クラス化する。

#### 型 & Null許容性
- 組み込み型（`int`, `string` 等）は明示的な型名を使用し、`var` は右辺から型が確実に判明する場合のみ使用する。
- `#nullable enable` を使用し、Nullの可能性がある変数にはNullable修飾子 `?` を付与して必ずNullチェックを行う。

#### Unity特有のNullチェックルール
- Unityの `UnityEngine.Object` 継承クラスは、算術比較演算子 (`!= null`, `== null`) を用いてNullチェックを行う。
- Null条件演算子 (`?.`)、Null結合演算子 (`??`)、パターンマッチング (`is null`, `is not null`, `is Object`) によるUnityオブジェクトのNullチェックは正常に動作しないため絶対に行わないこと。」

#### RPC およびネットワーク同期のガイドライン
- **RPCは最小限に:** 共有の必要性を十分に吟味し、データはスリムに保つ。計算は受信側ではなく送信側（事前）で済ませること。
- **位置情報の扱い:** AmongUsは非同期なため、位置情報は送信前にローカルで計算を完了させておくこと。
- **`IsDirty` は原則 `true` にしない:** 
  - 高コストなシリアライズ・デシリアライズが発生するため、「全ユーザーの状態を完全に一致させる必要性」がある場合以外は設定しないこと。
  - `UpdateSystem` で自動シンクロされるため、ホスト等の個別処理により不整合が生じる場合のみ使用する。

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

#### 命名規則
- **クラス / レコード / 構造体 / 列挙型**: PascalCase (`UserManager`, `PaymentProcessor`)
- **インターフェース**: `I` から始まるPascalCase (`IRole`, `IMeetingHud`)
- **public / protected メンバー（プロパティ / メソッド / フィールド）**: PascalCase (`RoleManager`, `CalculateTotal()`)
- **private メンバー（フィールド / メソッド）**: camelCase (`gameResult`, `computeResult()`)

#### 名前空間 & usingディレクティブ
- 名前空間の宣言はファイルスコープ名前空間を使用する (`namespace MyMod.Collection;`)。
- `using` ディレクティブは以下の順序でアルファベット順にソートして記述する:
  1. .NET 標準ライブラリ (`System.*`)
  2. 外部ライブラリ / DLL (`InnerNet` 等)
  3. 自身のライブラリ / Modモジュール (`ExtremeRoles.*`)
- エイリアス定義は `using` と `namespace` 宣言の間に配置する。
