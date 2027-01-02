# ExtremeRoles.DebugApi 開発・利用ガイド

`ExtremeRoles.DebugApi` は、Among Us（ExtremeRoles 環境）を HTTP REST API (`http://localhost:57700/debug/...`) 経由で起動・状態観測・入力エミュレート・検証するための開発/テスト用 BepInEx プラグインです。

## 1. 起動方法（Visual Studio launchSettings 準拠）

`ExtremeRoles.DebugApi/Properties/launchSettings.json` および `ExtremeRoles/Properties/launchSettings.json` に従い、環境変数 `AmongUs` 配下の `Among Us.exe` を起動します。

```powershell
Start-Process "$env:AmongUs\Among Us.exe"
```

### 必須 DLL（依存関係）
`ExtremeRoles.DebugApi` は `ExtremeRoles` 本体および `ExtremeRoles.Test` に `HardDependency` を持つため、対象環境の `BepInEx\plugins` に以下 3 ファイルをすべて配置すること（不足するとロード失敗し `/debug/.../` が HTTP 404 になる）。

- `ExtremeRoles.dll`
- `ExtremeRoles.Test.dll`
- `ExtremeRoles.DebugApi.dll`

### Config / 環境変数
- `EnableRemoveAccount` (BepInEx Config, 既定 `true`): EOS/アカウント認証をスキップしてローカル検証を可能にします。
- `AutoHostLobbyOnStartup` (BepInEx Config, 既定 `false`) / 環境変数 `EXR_DEBUG_API_AUTO_HOST=1`: 起動直後に自動でローカルロビーへ遷移します。
- `RecordPath` (BepInEx Config, 既定 `""`): 画面録画の出力先フォルダパス。ファイル名は `<yyyyMMdd_HHmmss>_<port>.mp4`（重複時は `_001` 連番）で自動生成されます。
- `FfmpegPath` (BepInEx Config, 既定 `"ffmpeg"`): 録画エンコードに使用する `ffmpeg` 実行ファイルのパス。
- 環境変数 `EXR_DEBUG_API_AUTO_RECORD=1`: `RecordPath` が設定されている場合、起動から終了まで自動で録画を保存します。
- 環境変数 `EXR_API_PORT` (`ExtremeRoles` Debug ビルド時のみ有効): 複数インスタンス同時起動時にベースポート `57700` から変更したい場合に指定します（例: `57701`）。

## 2. 既存 API との併用方針

`ExtremeRoles.DebugApi` は `ExtremeRoles.Module.ApiServer`（同一ポート）上で動作します。オプション変更・チャット・翻訳・役職フィルター・シミュレーション等の機能は `ExtremeRoles` 本体側の既存 API に実装されているため、重複エンドポイントは設けず、**必要に応じて既存の API を叩くこと**。

### HTTP / JSON 呼び出し時の共通制約
- **URL**: `http://localhost:<port>/...` のみ受理（`127.0.0.1` は HTTP 400）。`POST /debug/lobby/join/` の JSON ボディ `ip` は `"127.0.0.1"` を指定する。
- **末尾スラッシュ必須**: 全パス末尾 `/` がないとルート辞書不一致で HTTP 400 切断になる。
- **文字コード**: ボディ付きリクエストは `Content-Type: application/json; charset=utf-8`。レスポンスは `charset` 省略の UTF-8 JSON。
- **Enum の入出力非対称**: `GET` レスポンスは `JsonStringEnumConverter` により文字列を返すが、`POST` / `PUT` のデシリアライズは未登録のため**整数値**を渡す（例: `OptionValueType`: `Bool=0`, `Byte=1`, `Int=2`, `UInt=3`, `Float=4`, `RoleBase=5`、`PUT /exr/option/` の `TabId` も整数）。
- **`null` キー省略**: `WhenWritingNull` 設定により `null` のプロパティはレスポンスから省略される。
- **実機検証時のハマり所・完了基準**: [extreme-roles-debug-api](../../.agents/skills/extreme-roles-debug-api/SKILL.md) を参照。

### 主な既存 API（`ExtremeRoles` 本体）
- `GET /au/lobby/`: ロビー情報・参加プレイヤー名一覧の取得
- `GET /au/option/`, `PUT /au/option/`: Among Us 本体オプション（マップ、インポスター人数、タスク数等）の取得・変更
- `GET /exr/option/`, `PUT /exr/option/`: ExtremeRoles オプションの取得・変更（`GET` はタブオブジェクトの JSON 配列、`PUT` のプリセット切替時は `202 Accepted` 空ボディ）
- `GET /exr/option/csv/`, `POST /exr/option/csv/`: ExtremeRoles オプションの CSV エクスポート・インポート
- `GET /au/chat/`, `POST /au/chat/`: チャット履歴取得・チャット送信
- `POST /au/translation/`, `POST /au/translation/batch/`: 翻訳テキストの取得
- `GET /exr/role/filter/`, `POST /exr/role/filter/`: 役職アサインフィルターの取得・変更
- `POST /exr/role/simulate/`: 役職アサインのシミュレーション

## 3. エンドポイント一覧（`/debug/...`）

### 状態取得
- `GET /debug/status/`: 現在の画面と状態を階層化 JSON で取得（`Scene`: `MainMenu` / `Lobby` / `InGame` / `Meeting` / `EndGame`、`Game`: `State` / `Progress` / `ClientRole` / `MapId` / `ActiveSabotages`、`Players`: `Total` / `Alive` / `Dummy`、`Debug`: `ReservedRolesCount` / `MovementEmulation` / `Recording`）
- `GET /debug/players/`: `{ "Players": [...], "LocalButtonLocks": { "Ability": false, "Report": false, "Kill": false } }` 形式。各プレイヤーは `Position` / `Role` / `Tasks` で階層化（`EndGame` 遷移中は `GameData is not available.`）
- `GET /debug/abilities/`: バニラ HUD ボタンと ExR アビリティボタンの状態・タイマー・`HotKey`・実行可否（`IsUse` / `IsLocked` / `IsAbilityActive`）・直近クリック結果（`LastClick`）・直近状態遷移（`LastStateChange`）
- `GET /debug/meeting/`: 会議状態と各プレイヤーの投票状況
- `GET /debug/tasks/?playerId=0`: 指定プレイヤー（省略時ローカル）のタスク一覧と座標
- `GET /debug/map/`: マップ情報（`MapId` / `MapName` / 部屋一覧・座標・Bounds / ベント一覧・座標・接続先 / ドア一覧・座標・開閉状態 `IsOpen` / アクティブなサボタージュ一覧）
- `GET /debug/roles/catalog/`: `SoloRoles` / `CombinationRoles` / `VanillaRoles` 一覧

### 進行制御・ダミー
- `POST /debug/lobby/host/`: メインメニューからローカルホストロビーを作成
- `POST /debug/lobby/host-online/`: 東京サーバー（`ExROfficialTokyo`）でオンラインホストロビーを作成
- `POST /debug/lobby/join/`: `{ "ip": "127.0.0.1" }` メインメニューからローカルロビーへ参加
- `POST /debug/lobby/leave/`: `OptionsMenuBehaviour` の `LeaveGameButton` をクリックしてロビーから退出
- `POST /debug/game/start/`: ロビーからゲーム開始（役職予約がある場合、参加プレイヤー全員分の割り当てが揃っていなければ `412` エラー）
- `POST /debug/game/end/`: 進行中ゲームを強制終了
- `POST /debug/game/return-lobby/`: リザルト画面からロビーへ復帰
- `POST /debug/dummies/spawn/`: `{ "count": 4, "prefix": "Bot_" }` または `{ "names": ["A", "B"] }`（ホスト以外に実プレイヤーがいる場合は `412` エラー）

### 役職予約（ゲーム開始時割り当て）
- `GET /debug/roles/assign/`: 現在の予約を取得
- `POST /debug/roles/assign/`: 次回ゲーム開始時の役職割り当てを予約（指定した ExR 役職のオプション値が未設定の場合、およびコンビ役職の同グループ必要メンバーが揃っていない場合は `400` エラー）
  ```json
  {
    "clearAfterAssign": true,
    "assignments": [
      { "playerId": 0, "soloRoleId": "Sheriff" },
      { "playerId": 1, "combinationType": "Lover", "combinationRoleId": "Lover", "groupId": 1, "anotherRoleId": "Sheriff" },
      { "playerId": 2, "combinationType": "Lover", "combinationRoleId": "Lover", "groupId": 1 },
      { "playerId": 3, "vanillaRole": "Impostor" }
    ]
  }
  ```
- `DELETE /debug/roles/assign/`: 予約クリア

### キー配置取得 & キーボード入力エミュレート
- `GET /debug/input/keybindings/`: バニラ (Rewired) と ExR アビリティの現在のキー配置を動的取得
- `POST /debug/input/key/`: `{ "action": "PrimaryAbility", "mode": "tap" }` または `{ "key": "F", "mode": "hold", "durationSeconds": 1.0 }`
- `POST /debug/input/move/`:
  - 方向移動: `{ "keys": ["W", "D"], "durationSeconds": 1.5 }` または `{ "x": 1, "y": 0, "durationSeconds": 1.0 }`
  - 目標歩行: `{ "mode": "walk_to", "targetX": 1.0, "targetY": -2.0, "stopDistance": 0.2, "timeoutSeconds": 5.0 }`
- `POST /debug/input/stop/`: 全仮想キーと移動エミュレートを停止
- `GET /debug/input/state/`: 現在の移動・押下中キー状態を取得
- `POST /debug/input/meeting-button/`: `{ "targetPlayerId": 1, "action": "select" | "confirm" | "cancel" | "ability", "buttonName": null }` 会議の `PlayerVoteArea` 選択および展開ボタン押下をエミュレート

### デバッグ補助操作
- `POST /debug/player/teleport/`: `{ "playerId": 0, "x": 0.0, "y": 0.0 }` または `{ "targetPlayerId": 1 }`
- `POST /debug/action/ability/`: `{ "slot": "PrimaryAbility", "setCooldown": 0.0 }`（`setCooldown` 省略時は `HotKey` タップ）
- `POST /debug/action/force-kill/`: `{ "killerId": 0, "targetId": 1, "unchecked": true, "useButton": false }`（`useButton: true` でキルボタン `DoClick()` 経由実行）
- `POST /debug/action/report/`: `{ "emergency": true }` / `{ "targetPlayerId": 1 }` / `{}` (最寄り)
- `POST /debug/action/vote/`: `{ "voterId": 0, "targetPlayerId": 1, "skip": false }`
- `POST /debug/meeting/proceed/`: 会議 `Results` 状態から進行（終了）（ホスト限定、非ホスト時は 412）
- `POST /debug/action/task/`: `{ "playerId": 0, "completeAll": true }`
- `POST /debug/action/vent/`: `{ "action": "enter", "ventId": 0 }`
- `POST /debug/action/sabotage/`: `{ "action": "repair_all" }` または `{ "action": "trigger", "systemType": "Reactor", "data": 128 }`（`systemType` は文字列・整数どちらでも指定可能）
- `POST /debug/test/run/`: `{ "mode": "asset" | "lobby" | "all" | "performance" | "translations", "filter": null }`（`ExtremeRoles.Test` ロード時にテストを実行。`asset` / `lobby` は `filter` でランナー名部分一致指定可能）

### 画面録画制御
- `GET /debug/record/`: 現在の録画状態（`State`: `Idle` / `Recording` / `Failed`, `OutputPath`, `ConfiguredDirectory`, `Fps`, `Width`, `Height`, `FramesWritten`, `DroppedFrames`, `ElapsedSeconds`, `LastError`）を取得
- `POST /debug/record/`: 録画の開始・停止・トグルを切り替え
  - `{ "enabled": true }` / `{ "enabled": false }` または `{ "action": "start" | "stop" | "toggle" }`（空ボディまたは両方省略時はトグル）
  - 任意の `path` で出力先フォルダを一時上書き可能（省略時は Config の `RecordPath` を使用）
  - 異常系（不正 `action`、状態競合、`RecordPath` 未設定、ffmpeg 失敗）はいずれも `400 Bad Request` を返却
