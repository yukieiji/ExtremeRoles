# ユニットテスト深掘り時に検出した本番コード不具合一覧

役職ユニットテストの深掘り・カバレッジ改善作業中に確認した本番コード（`ExtremeRoles/`）の既知不具合。
本ブランチでは本番コードを変更せず、事象・該当箇所・影響のみを記録する。

## 1. `HeroAcademia.UpdateVigilante`: 判定ループ内で人数カウントを加算

- **該当箇所**: `ExtremeRoles/Roles/Combination/HeroAcademia.cs`（`UpdateVigilante`）
- **内容**: `crewNum` / `impNum` を加算しながら同じループ内で `Vigilante` の勝利・遷移条件を判定している。
- **影響**: プレイヤー走査順によって判定結果がぶれる可能性がある。

## 2. `Psychic`: `Deserialize` の読込・対象陣営漏れ

- **該当箇所**: `ExtremeRoles/Roles/Solo/Crewmate/Psychic.cs`（`TeamCounter.Deserialize` / `AlivePlayerCounter.Deserialize`）
- **内容**:
  - `TeamCounter.Deserialize` が 1 件分の `roleId` のみ読み込んでいる。
  - `AlivePlayerCounter.Deserialize` が `Liberal` 陣営を取りこぼしている。
- **影響**: 同期データ復元時のカウント不整合。

## 3. `Eater.RoleSpecificInit`: `AbilityCount` 上限制御の上書き

- **該当箇所**: `ExtremeRoles/Roles/Solo/Neutral/Eater.cs`（`RoleSpecificInit`）
- **内容**: `RoleSpecificInit()` 内で `AbilityCount` を `halfPlayerNum` に制限しているが、直後に呼ばれる `RoleAbilityInit()` がオプション値で上書きする。
- **影響**: プレイヤー人数に応じた能力回数上限が反映されない。

## 4. `Umbrer.isInfectOtherPlayer`: 除外条件が `||` になっている

- **該当箇所**: [Umbrer.cs](../../ExtremeRoles/Roles/Solo/Neutral/Umbrer.cs)（383 行目付近 `isInfectOtherPlayer`）
- **内容**: `(playerInfo.PlayerId != sourcePlayerId || playerInfo.PlayerId != rolePlayerId)` と `||` になっており、意図された `&&` ではない。
- **影響**: `sourcePlayerId != rolePlayerId` のとき条件が常に真となり、除外対象（感染元・Umbrer 本人）がフィルタされない。

## 5. `Miner.removeMine`: `mine == null` 経路で null チェックなしに破棄

- **該当箇所**: [Miner.cs](../../ExtremeRoles/Roles/Solo/Neutral/Miner.cs)（138 行目付近 `removeMine`）
- **内容**: `Update()` から `mine == null` のときに `removeMine` が呼ばれる経路があるが、`removeMine` 内で `Object.Destroy(mine.gameObject)` を null チェックなしで実行している。
- **影響**: `mine` が既に破棄済み／null の場合に `NullReferenceException` が発生する可能性がある。

## 6. `Shooter.RoleSpecificInit`: `isNoneAwakeWhenShoot` 代入漏れ（連鎖代入）

- **該当箇所**: [Shooter.cs](../../ExtremeRoles/Roles/Solo/Impostor/Shooter.cs)（465〜467 行目付近 `RoleSpecificInit`）
- **内容**:
  ```csharp
  this.isNoneAwakeWhenShoot =

  this.isAwake = this.isAwake ||
      (
          this.awakeKillCount <= 0 &&
          this.awakeImpNum >= GameOptionsManager.Instance.CurrentGameOptions.GetInt(
              Int32OptionNames.NumImpostors)
      );
  ```
  `this.isNoneAwakeWhenShoot` の行末セミコロンが抜けており、オプション値ではなく `this.isAwake` の評価結果で上書きされる。
- **影響**: `NoneAwakeWhenShoot` オプション設定が効かず、覚醒状態に応じて誤った値がセットされる。

## 7. `Smasher.UseAbility`: BodyGuard 防御時に未初期化の `prevKillCool` でキルクールを上書き

- **該当箇所**: [Smasher.cs](../../ExtremeRoles/Roles/Solo/Impostor/Smasher.cs)（70〜100 行目付近 `UseAbility` / `featKillPenalty`）
- **内容**:
  `KillResult.BlockedToBodyguard` 分岐が `this.prevKillCool = PlayerControl.LocalPlayer.killTimer;` の代入より前に `featKillPenalty(killer)` を呼ぶ。
- **影響**: 初回は `prevKillCool == 0f`、2 回目以降は前回成功時の古い `prevKillCool` で `killer.killTimer` が上書きされる。
