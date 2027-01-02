---
name: extreme-roles-debug-api
description: ExtremeRoles.DebugApi および内蔵 REST API (/au/..., /exr/..., /debug/...) を使った実機検証のワークフロー・注意点。複数クライアント検証方針、会議・キル防御・アビリティ・リベラル陣営の検証手順・完了基準を確認するときに使用する。
---
# ExtremeRoles DebugApi 実機検証ガイド

エンドポイント一覧・ポート（既定 `57700` / Debug ビルド時のみ `EXR_API_PORT`）・必須 3 DLL・HTTP/JSON 共通制約・レスポンス構造の正本は [DEBUG_API.md](../../../doc/dev/DEBUG_API.md)。本スキルでは **実機検証の運用手順・ハマり所・完了基準** をまとめる。

## 1. オプション変更・役職予約の注意点
- **バニラオプション (`PUT /au/option/`)**:
	- `ValueType` は `OptionValueType` 整数（`Bool=0`, `Byte=1`, `Int=2`, `UInt=3`, `Float=4`, `RoleBase=5`）。
	- 少人数検証（4〜6人）でインポスター既定 3 のままだと即終了するため、`{"ValueType":2,"OptionName":1,"NewValue":1}` で 1 に下げる。
	- マップ変更: `{"ValueType":1,"OptionName":1,"NewValue":<MapId>}`（`0`: Skeld, `1`: MiraHQ, `2`: Polus, `4`: Airship, `5`: Fungle）。
- **ExR オプション (`PUT /exr/option/`)**:
	- `TabId`（整数）・`CategoryId`・`OptionId`・`Selection`（生値ではなくレンジの 0 始まりインデックス）を指定する。
	- 子オプション変更前に必ず SpawnRate（`OptionId=50`）を有効化する。`Min*` 変更で `Max*` レンジが動的再生成されるため都度確認する。
- **役職予約 (`POST /debug/roles/assign/`)**:
	- コンビ役職は同グループ必要メンバー全員分を予約し、対象オプションを有効化する。全員分揃っていないと開始時に `412` エラー。
- **エラー黙殺禁止**: API エラーや想定外レスポンスをスキップして検証完了扱いにしない。

## 2. 検証構成 & 進行の注意点
- **Bot（ダミー）ではなく複数クライアントを優先**: 複数プレイヤー対象のアビリティ、RPC 同期、タスク配分、会議挙動、役職変化は複数クライアントで検証する（ダミー混在は `InvalidCastException` 等の副作用の原因になることがある）。
- **ゲーム開始後の待機**: `Scene == "InGame"` ではなく `Game.Progress == "Task"` まで待つ（イントロ中は `Ability button not found` になる）。
- **死亡・陣営変化の即終了回避**: 4 人構成（クルー 2・インポスター 1・第三陣営 1）では 1 人死亡や継承で即 `GameEnd` になるため、死亡後移動・死体削除・複数回操作の確認は **5 人以上**、または Crewmate の代わりにキル持ちニュートラル（`Jackal` 等）を配置して試合継続させる。
- **再戦 & ログ差分**: 再戦時は `POST /debug/game/end/` の数秒後に全ポートへ `POST /debug/game/return-lobby/` を送る。`BepInEx\LogOutput.log` は操作前の行数を記録し、操作後の差分だけ確認する。

## 3. 操作別の罠（会議・キル・アビリティ・リベラル）
- **会議の投票・ボタン操作**:
	- 会議開始直後に投票せず、`GET /debug/meeting/` で `State == "NotVoted"` を待ってから投票・操作する（議論時間は 0 秒設定が効率的）。
	- `PlayerVoteArea` 選択・確定・キャンセル・役職会議ボタンは正規 UI 経路 `POST /debug/input/meeting-button/`（`action`: `"select"` / `"confirm"` / `"cancel"` / `"ability"`）を使う。
	- 全員投票後 `State == "Results"` になったら、ホストへ `POST /debug/meeting/proceed/` を送ってタスクフェーズへ復帰する（非ホストへ送ると HTTP 412）。
- **キル防御などのフック検証**:
	- `POST /debug/action/force-kill/` の既定経路は `KillButtonPatch`（`TryKilledFrom`）を経由しない。防御検証時は `{ "killerId": 2, "targetId": 0, "useButton": true }` で `KillButton.DoClick()` 経由で実行する。
- **アビリティのクールダウン解除と発動**:
	- `POST /debug/action/ability/` の `setCooldown: 0.0` 指定は **解除のみ** で発動しない。
	- `GET /debug/abilities/` で `State == "Ready"` を確認した上で、`POST /debug/input/key/`（`{ "key": "<HotKey>", "mode": "tap" }`）を送って発動する（`hold` より `tap` が安定）。
	- 一定時間発動・遅延発火する能力はコードで `activeTime` や遷移仕様を確認し、`Activating` → `CoolDown` / `None` 遷移完了まで待ってから成否判定する。
	- 壁・テーブル付近のキルは死体がコライダーに干渉するため、開けた座標（例: Skeld カフェテリア `(0.0, -2.5)`）へテレポートしてから検証する。
- **既知の DebugApi / 入力の罠**:
	- `KeyBindingResolver` の Rewired コレクション列挙で `InvalidOperationException: List was changed.` が発生することがある。
	- `GET /debug/tasks/` が特定マップ/タスク（例: Fungle `RoleTask SubmitScan`）で HTTP 500 になる場合は `POST /debug/action/task/` へ `taskId` 指定で回避する。
	- `POST /debug/action/sabotage/` の `systemType` は文字列・整数の両対応（詳細は [DEBUG_API.md](../../../doc/dev/DEBUG_API.md) 参照）。
- **リベラル陣営の検証**:
	- `Leader` を同時にアサインしないと資金加算・勝利判定等が機能しないケースが多い（`LiberalMoneyBankSystem` の前提）。
	- `Leader` / `Dove` / `Militant` は `POST /debug/roles/assign/` の `soloRoleId` で直接指定可能。通常アサイン時は `GeneralTab (TabId=0)` / `RoleSpawnCategory (CategoryId=5)` の `MinLiberal (OptionId=6)`・`MaxLiberal (OptionId=7)` と、`LiberalSetting (CategoryId=7)` の `ミリタント ロール数 最小 (OptionId=23)`・`最大 (OptionId=24)` を設定する。
	- 資金増加はホスト側 `BepInEx\LogOutput.log` の `まねー: <金額>` / `ブースト: <倍率>` で確認できる。

## 4. 検証完了基準
- 必ず対象機能の核心経路（例: 能力の `奪う` だけでなく `執行`、恐喝成立による会議投票ブロック状態、資金増加、`AnotherRoleId` 更新、別マップ動作等）まで実状態を確認する。
- 役職アイコン・会議ボタンアイコン（白背景に溶け込んでいないか等）・ボタン文言・翻訳キーの表示を画面キャプチャや目視で確認する。問題を見つけた場合は `*AssetLoadRunner` 回帰テスト追加を検討する。
