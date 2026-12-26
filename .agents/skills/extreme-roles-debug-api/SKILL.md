---
name: extreme-roles-debug-api
description: >-
  ExtremeRoles.DebugApi および内蔵 REST API (/au/..., /exr/..., /debug/...) を使った実機検証の共通規約・注意点。
  ポート設定、API リクエスト/レスポンスの罠、複数クライアント検証方針、会議・キル防御・アビリティ・リベラル陣営の検証手順・完了基準を確認するときに使用する。
---

# ExtremeRoles DebugApi 実機検証ガイド

エンドポイント一覧の正本は [DEBUG_API.md](../../../doc/dev/DEBUG_API.md)。本スキルでは **共通の制約・ハマり所・検証完了基準** をまとめる。

> [!IMPORTANT]
> ローカル PC 固有の Among Us パス・ポート割当・DLL 配置・起動コマンドを定義したローカル専用スキル（`.agents/skills/*.local/SKILL.md`）が存在する場合、作業開始前に必ず最初に読むこと。

## 1. ポート設定 & 既存 API 併用
- `ApiServer` のベースポートは `57700`。
- 他インスタンスとポート競合する場合は、**Debug ビルド時のみ**環境変数 `EXR_API_PORT`（例: `$env:EXR_API_PORT = "57701"`）で切り替える。
- オプション変更・チャット・翻訳・役職フィルター・シミュレーション等は重複実装せず、`ExtremeRoles` 本体の既存 `/au/...`・`/exr/...` API を併用する。
- `ExtremeRoles.DebugApi` は `ExtremeRolesTestPlugin.Id` への `HardDependency` を持つため、実行環境の `BepInEx\plugins` には **`ExtremeRoles.dll` / `ExtremeRoles.DebugApi.dll` に加えて `ExtremeRoles.Test.dll` が必須**。不足すると DebugApi がロードされず `/debug/.../` が 404 になる。

## 2. HTTP / JSON 呼び出し時の必須規約
- **URL**: `http://localhost:<port>/...` のみ受理（`127.0.0.1` は HTTP 400）。ただし `POST /debug/lobby/join/` の JSON `ip` は `"127.0.0.1"`。
- **末尾スラッシュ必須**: 全パス末尾 `/` がないと辞書不一致で HTTP 400 切断される。
- **文字コード**: リクエストボディは `Content-Type: application/json; charset=utf-8`。レスポンスは `charset` 省略の UTF-8 JSON のため、PowerShell 5.1 ではバイト配列を UTF-8 デコードする。
- **Enum の入出力非対称**: `GET` は `JsonStringEnumConverter` で文字列を返すが、`POST` / `PUT` の `DeserializeJson` は未登録のため **整数値** を渡す。
- **レスポンス構造（推測禁止・実構造で確認）**:
  - `GET /debug/status/`: 階層化 PascalCase（`Scene`, `Game.State`, `Game.Progress`, `Game.ClientRole`, `Game.MapId`, `Game.ActiveSabotages`, `Players`, `Debug.ReservedRolesCount`, `Debug.MovementEmulation`, `Debug.Recording`）。`screen` ではない。
  - `GET /debug/players/`: `{ "Players": [...] }` でラップされたオブジェクト（`EndGame` 遷移中は `GameData is not available.`）。
  - `GET /exr/option/`: タブオブジェクトの JSON 配列。
  - `WhenWritingNull` により `null` キーは省略される。
- **エラー黙殺禁止**: API 呼び出しエラーや想定外レスポンスをスキップして検証完了扱いにしない。

## 3. オプション変更・役職予約
- **バニラオプション (`PUT /au/option/`)**:
  - `ValueType` は `OptionValueType` 整数（`Bool=0`, `Byte=1`, `Int=2`, `UInt=3`, `Float=4`, `RoleBase=5`）。
  - 少人数検証（4〜6人）でインポスター既定 3 のままだと即終了するため、`{"ValueType":2,"OptionName":1,"NewValue":1}` で 1 に下げる。
  - マップ変更: `{"ValueType":1,"OptionName":1,"NewValue":<MapId>}`（`0`: Skeld, `1`: MiraHQ, `2`: Polus, `4`: Airship, `5`: Fungle）。
- **ExR オプション (`PUT /exr/option/`)**:
  - キーは `TabId`（**整数**、文字列不可）/ `CategoryId` / `OptionId` / `Selection`（生値ではなくレンジの 0 始まりインデックス）。
  - 役職の子オプションを変更する前に、必ず SpawnRate（`OptionId=50`）を有効化する。
  - `Min*` 変更で `Max*` レンジが動的再生成されるため都度確認する。
- **役職予約 (`POST /debug/roles/assign/`)**:
  - コンビ役職は `combinationType` / `combinationRoleId` 等で同グループ必要メンバー全員分を予約し、対象オプションが有効であること。
  - ゲーム開始時は参加プレイヤー全員分の割り当てが揃っていないと `412` エラー。

## 4. 検証構成 & 進行の注意点
- **Bot（ダミー）ではなく複数クライアントを優先**: 複数プレイヤー対象のアビリティ、RPC 同期、タスク配分、会議挙動、役職変化は複数クライアントで検証する（人数不足時はインスタンスを追加する）。ダミー混在は `InvalidCastException` 等の副作用の原因になることがある。
- **ゲーム開始後の待機**: `Scene == "InGame"` ではなく `Game.Progress == "Task"` まで待つ（イントロ中は `Ability button not found` になる）。
- **死亡・陣営変化の即終了回避**: 4 人構成（クルー 2・インポスター 1・第三陣営 1）では 1 人死亡や継承で即 `GameEnd` になるため、死亡後移動・死体削除・複数回操作の確認は **5 人以上**、または Crewmate の代わりにキル持ちニュートラル（`Jackal` 等）を配置して試合継続させる。
- **再戦 & ログ差分**: 再戦時は `POST /debug/game/end/` の数秒後に全ポートへ `POST /debug/game/return-lobby/` を送る。`BepInEx\LogOutput.log` は操作前の行数を記録し、操作後の差分だけ確認する。

## 5. 操作別の罠（会議・キル・アビリティ・リベラル・視覚確認）
- **会議の投票・ボタン操作**:
  - 会議開始直後に投票するとバグるため、`GET /debug/meeting/` で `State == "NotVoted"` を待ってから投票・操作を行う（議論時間は 0 秒設定が効率的）。
  - `PlayerVoteArea` 選択・確定・キャンセル・役職会議ボタンは正規 UI 経路 `POST /debug/input/meeting-button/`（`action`: `"select"` / `"confirm"` / `"cancel"` / `"ability"`）を使用する。
  - 全員投票後 `State == "Results"` になったら、全クライアントへ `POST /debug/meeting/proceed/`（`MeetingHud.ProceedButton` クリック経由）を送ってタスクフェーズへ復帰する。
- **キル防御などのフック検証**:
  - `POST /debug/action/force-kill/` は既定では `CmdCheckMurder` / `RpcUncheckMurderPlayer` 直接呼び出しのため `KillButtonPatch`（`TryKilledFrom`）を経由しない。
  - キル防御検証時は `{ "killerId": 2, "targetId": 0, "useButton": true }` で `KillButton.DoClick()` 経由で実行する。
- **アビリティのクールダウン解除と発動**:
  - `POST /debug/action/ability/` に `setCooldown: 0.0` を指定した場合は **解除のみ** で発動しない。
  - `GET /debug/abilities/` で `State == "Ready"` を確認した上で、`POST /debug/input/key/`（`{ "key": "<HotKey>", "mode": "tap" }`）を送って発動する（`hold` より `tap` が安定）。
  - 能力には **一定時間発動** や **一定時間後に発火** するものがある。必ずコードで `activeTime` や遷移仕様を確認し、`Activating` → `CoolDown` / `None` 遷移完了まで待ってから成否判定する。
  - スポーン直後など壁・テーブル付近でキルすると死体がコライダーに干渉するため、開けた座標（例: Skeld カフェテリア `(0.0, -2.5)`）へテレポートしてから検証する。
- **既知の DebugApi / 入力の罠**:
  - `KeyBindingResolver` の Rewired コレクション列挙で `InvalidOperationException: List was changed.` が発生することがある。
  - `GET /debug/tasks/` が特定マップ/タスク（例: Fungle `RoleTask SubmitScan`）で HTTP 500 になる場合は `POST /debug/action/task/` へ `taskId` 指定で回避する。
  - `POST /debug/action/sabotage/` の `systemType` は数値指定等、実ハンドラの受け入れ型を確認する。
- **リベラル陣営の検証**:
  - `Leader`（リーダー）を同時にアサインしないと資金加算・勝利判定等が機能しないケースが多い（`LiberalMoneyBankSystem` の前提）。
  - `Leader` / `Dove` / `Militant` は `POST /debug/roles/assign/` の `soloRoleId` で直接指定可能。
  - 通常アサインで検証する場合は、`GeneralTab (TabId=0)` / `RoleSpawnCategory (CategoryId=5)` の `MinLiberal (OptionId=6)`・`MaxLiberal (OptionId=7)` と、`LiberalSetting (CategoryId=7)` の `ミリタント ロール数 最小 (OptionId=23)`・`最大 (OptionId=24)` を設定する。
  - 資金増加はホスト側 `BepInEx\LogOutput.log` の `まねー: <金額>` / `ブースト: <倍率>` で確認できる。

## 6. 検証完了基準（虚偽 OK の防止）
- **「ログエラー 0 件」だけで完了にしない**。必ず対象機能の核心経路（例: 能力の `奪う` だけでなく `執行`、恐喝成立による会議投票ブロック状態、資金増加、`AnotherRoleId` 更新、別マップ動作等）まで実状態を確認する。
- **画像・テキスト表示確認**: 役職アイコン・会議ボタンアイコン（白背景に溶け込んでいないか等）・ボタン文言・翻訳キーが正しく表示されることを画面キャプチャや目視確認を含めてチェックする。問題を見つけた場合は `*AssetLoadRunner` 回帰テスト追加を検討する。
