# 役職ユニットテスト・カバレッジチェックリスト

`ExtremeRoles/Roles`・`ExtremeRoles/GhostRoles` と `ExtremeRoles.UnitTest` の突合、および `Microsoft.Testing.Extensions.CodeCoverage`（Cobertura XML、`final_full_cov.xml`）による計測結果。

> [!IMPORTANT]
> 作業開始時は `develop/v2027.1.27-NewWave` ブランチから `Skills` と `.mockbuilder` を持ってきて作業すること。

> [!NOTE]
> 表記: `line% / branch%`（本体クラス基準）。ヘッドレス IL2CPP 環境でモック不可な経路（`new GameObject(...).transform` / `MapOptions.set_Mode` / `DynamicAdapter` `TypeLoadException` / `ExtremeMultiModalAbilityButton` 等）は備考欄に記載。

## Solo - Crewmate

- [x] `Agency` — `83.8% / 56.7%`
- [x] `Bait` — `100.0% / 97.2%`
- [x] `Bakary` — `100.0% / 100.0%`
- [x] `BodyGuard` — `52.0% / 30.1%`（`ShildFeatedPlayer` `91.3% / 72.2%`）※ 既存フルスイート失敗 1 件あり
- [x] `Captain` — `85.3% / 77.8%`
- [x] `Carpenter` — `51.6% / 44.7%`
- [x] `CEO` — `80.9% / 56.0%`（`Handler` `100.0% / 100.0%`）
- [x] `Charger` — `75.8% / 62.1%`
- [x] `CurseMaker` — `89.7% / 74.4%`
- [x] `Delusioner` — `61.1% / 55.4%`（`Handler` `50.5% / 38.3%`）※ 既存フルスイート失敗 1 件あり
- [x] `Echo` — `85.7% / 75.0%`
- [x] `Exorcist` — `91.7% / 84.8%`
- [x] `Fencer` — `99.1% / 90.9%`（`Handler` `100.0% / 100.0%`）
- [x] `Forestaller` — `97.6% / 96.9%`
- [x] `Gambler` — `98.1% / 100.0%`
- [x] `Inspector` — `85.5% / 85.7%`
- [x] `Invisible` — `81.0% / 50.0%`（`Handler` `100.0% / 100.0%`）
- [x] `Itako` — `68.2% / 51.3%`
- [x] `Jailer` — `72.1% / 40.2%`
  - [x] `Lawbreaker` — `91.1% / 94.4%`
  - [x] `Yardbird` — `67.9% / 67.9%`
- [x] `LoggerRole` — `83.8% / 73.5%`（`DetectorData` `100.0% / 100.0%`, `DetectorBehavior` `100.0% / 66.7%`）
- [x] `Loner` — `89.1% / 50.0%`（`Handler` `100.0% / 100.0%`）
- [x] `Maintainer` — `88.1% / 100.0%`
- [x] `Mayor` — `89.2% / 64.3%`
- [x] `Moderator` — `93.7% / 96.9%`
- [x] `Neet` — `100.0% / 100.0%`
- [x] `Opener` — `96.9% / 100.0%`
- [x] `Photographer` — `98.8% / 100.0%`
- [x] `Psychic` — `97.0% / 83.3%`（`TeamCounter` `100.0% / 100.0%`, `AlivePlayerCounter` `79.1% / 71.9%`）
- [x] `Resurrecter` — `71.1% / 55.1%`
- [x] `ScannerRole` — `81.6% / 58.6%`
- [x] `Screamer` — `100.0% / 100.0%`（`Handler` `97.1% / 81.8%`）
- [x] `Sheriff` — `95.1% / 92.9%`
- [ ] `SpecialCrew` — `100.0% / 100.0%`（対象外: 固有オプション・固有ロジックなし）
- [x] `Summoner` — `74.9% / 75.9%`（※ `CreateAbility` は `ExtremeMultiModalAbilityButton` の `get_transform()` 制約）
- [x] `Supervisor` — `81.9% / 90.0%`（※ `UseAbility` は `MapOptions.set_Mode` 未実装のため Skip）
- [x] `Survivor` — `98.5% / 81.2%`
- [x] `Teleporter` — `52.5% / 14.3%`（`TeleporterAbilityBehavior` `100.0% / 100.0%` ※ `SetPortal`/`setPartFromMapJsonInfo` は `new GameObject().transform` 制約）
- [x] `TimeMaster` — `88.1% / 76.2%`（`Handler` `89.1% / 80.0%`）
- [x] `Watchdog` — `97.7% / 90.0%`
- [x] `Whisper` — `95.9% / 82.7%`

## Solo - Impostor

- [x] `AssaultMaster` — `91.2% / 76.5%`
- [x] `Blackmailer` — `87.1% / 82.1%`
- [x] `Bomber` — `96.0% / 70.7%`
- [x] `BountyHunter` — `95.3% / 86.4%`
- [x] `Boxer` — `91.6% / 69.2%`
- [x] `Carrier` — `99.2% / 89.3%`
- [x] `Commander` — `97.9% / 87.5%`
- [x] `Cracker` — `90.5% / 78.6%`
- [x] `Crewshroom` — `100.0% / 100.0%`
- [x] `Darkpointer` — `100.0% / 85.7%`（`DarkpointerButtonActivator` `100.0% / 100.0%`）
- [x] `Evolver` — `96.7% / 83.3%`
- [x] `Faker` — `100.0% / 92.9%`
- [x] `Flasher` — `59.7% / 35.0%`（`Handler` `82.0% / 79.3%`, `Timeline` `100.0% / 100.0%`）
- [x] `Glitch` — `87.0% / 83.3%`
- [x] `Hijacker` — `84.3% / 66.7%`（`HijackerStatus` `100.0% / 100.0%`）
- [x] `Hypnotist` — `60.1% / 50.5%`（※ パーツ設置は `new GameObject().transform` 制約）
  - [x] `Doll` — `31.2% / 27.8%`（`DollStatus` `100.0% / 100.0%`）
- [x] `LastWolf` — `96.3% / 94.4%`
- [x] `Legislator` — `99.2% / 88.2%`
- [x] `Magician` — `96.0% / 87.5%`
- [x] `Mery` — `69.2% / 50.0%`（※ `Camp` は `new GameObject("MaryCamp").transform` 制約）
- [x] `Nullifier` — `97.2% / 66.7%`
- [x] `OverLoader` — `96.3% / 79.3%`
- [x] `Painter` — `97.7% / 87.5%`
- [x] `PsychoKiller` — `80.0% / 65.0%`
- [x] `Raider` — `78.7% / 52.9%`（※ `Gui` は `new GameObject("RaiderGUI").transform` + `SimpleButton` 制約）
- [x] `RemoteKiller` — `39.2% / 19.4%`（`PurgeHandler` `73.3% / 21.4%`, `RobHandler` `70.6% / 38.5%`）
- [x] `Retaliator` — `96.1% / 89.7%`（`Handler` `69.7% / 26.9%`）
- [x] `SandWorm` — `99.1% / 93.8%`（`Activator` `100.0% / 100.0%`, `Behavior` `100.0% / 92.9%`）
- [x] `Scavenger` — `25.0% / 0.0%`（※ 4 武器クラスが `GameObject` / `AssetBundle` 多数依存）
- [x] `Shooter` — `97.6% / 86.7%`（※ `Shooter.cs:465-467` の `isNoneAwakeWhenShoot` 代入バグを検出）
- [x] `SlaveDriver` — `88.0% / 60.7%`
- [x] `Slime` — `70.6% / 41.2%`（※ `setPlayerSpriteToConsole` は `new GameObject("MorphConsole").transform` 制約）
- [x] `Smasher` — `97.1% / 78.6%`
- [ ] `SpecialImpostor` — `100.0% / 100.0%`（対象外: 固有オプション・固有ロジックなし）
- [x] `Terorist` — `96.1% / 88.9%`
- [x] `Thief` — `87.9% / 80.0%`
- [x] `TimeBreaker` — `100.0% / 100.0%`
- [x] `UnderWarper` — `84.1% / 75.6%`
- [x] `YoYo` — `80.6% / 77.3%`（`YoYoAbilityBehavior` `96.0% / 90.0%`）
- [x] `Zombie` — `81.1% / 64.2%`

## Solo - Neutral（全主役職 80% 以上達成）

- [x] `Alice` — `95.0% / 80.4%`
- [x] `Artist` — `84.6% / 67.9%`
- [x] `DeepOne` — `100.0% / 91.7%`（`Handler` `87.0% / 50.0%`）※ `ModifiedVote`/`GetModdedVoteInfo` の `IsBlockExile` 条件反転バグあり
- [x] `Eater` — `92.5% / 74.4%`（※ `RoleAbilityInit` が `AbilityCount` 上書きする既知バグあり）
- [x] `FemmeFatale` — `87.7% / 54.7%`（`KillBlockHandler` `91.5% / 75.0%`, `KillCoolBoostHandler` `100.0% / 100.0%`）
- [x] `Hatter` — `91.6% / 76.7%`
- [x] `Heretic` — `92.1% / 71.2%`（`KillModeActive` `100.0% / 100.0%`）
- [x] `Imitater` — `87.1% / 72.1%`（`Handler` `89.5% / 75.0%`）
- [x] `IronMate` — `87.5% / 78.6%`（`Handler` `100.0% / 100.0%`）
- [x] `Jackal` — `87.9% / 73.2%`
  - [x] `Sidekick` — `45.7% / 28.6%`
  - [x] `Shepherd` — `30.7% / 0.0%`
  - [x] `Furry` — `15.4% / 0.0%`
- [x] `Jester` — `95.7% / 63.6%`
- [x] `Madmate` — `98.4% / 76.3%`
- [x] `Mastermind` — `80.6% / 73.5%`（※ `IntroEndSetUp` は `new GameObject("BottomLeft").transform` 制約）
- [x] `Miner` — `80.6% / 68.1%`（※ `Miner.cs:138` の `removeMine` null チェック漏れバグあり）
- [x] `Missionary` — `89.8% / 72.2%`
- [x] `Monika` — `95.9% / 79.2%`（`Handler` `100.0% / 100.0%`）
- [x] `Punisher` — `85.4% / 81.6%`
- [x] `Queen` — `80.1% / 63.9%`
  - [x] `Servant` — `34.4% / 32.1%`
  - [x] `Knight` — `24.7% / 0.0%`
  - [x] `Pawn` — `34.9% / 0.0%`
- [x] `TaskMaster` — `94.3% / 90.0%`
- [x] `TotoCalcio` — `95.3% / 88.1%`（`BetPlayerInfo` `100.0% / 100.0%`）
- [x] `Tucker` — `81.2% / 63.9%`
  - [x] `Chimera` — `84.1% / 77.5%`
- [x] `Umbrer` — `88.2% / 75.0%`（※ `Umbrer.cs:383` の `||` バグあり）
- [x] `Yandere` — `92.4% / 74.5%`（`KillTarget` `100.0% / 86.4%`）
  - [x] `Intimate` — `31.2% / 0.0%`
  - [x] `Surrogator` — `26.4% / 9.1%`
- [x] `Yoko` — `83.6% / 57.5%`

## Solo - Liberal

- [x] `Addict` — `47.3% / 44.1%`
- [x] `Delta` — `67.5% / 55.3%`
- [x] `Dove` — `100.0% / 100.0%`
- [x] `Embezzle` — `54.1% / 20.5%`
- [x] `Encloser` — `74.0% / 46.2%`（`EncloserPolygon` `89.5% / 88.0%`）
- [x] `Junker` — `82.8% / 50.0%`（※ 既存フルスイート失敗 4 件あり: `EchoRoleTests.cs:91` からの `Sprite.NativeClassPtr` リーク）
- [x] `Leader` — `91.4% / 70.6%`（`Handler` `100.0% / 50.0%`, `Visual` `100.0% / 100.0%`）
- [x] `Martyr` — `50.0% / 50.0%`
- [x] `Militant` — `90.0% / 100.0%`
- [x] `Scapeactor` — `100.0% / 60.0%`
- [x] `Snatcher` — `100.0% / 50.0%`（`Handler` `60.5% / 57.1%` ※ `TryCast<NormalPlayerTask>` で `DynamicAdapter` `TypeLoadException` 制約）
- [x] `SpecialDove` — `100.0% / 50.0%`
- [x] `SpecialMilitant` — `100.0% / 100.0%`

## Combination

- [x] `Accelerator` — `Manager` `100.0% / 100.0%`, `Role` `60.0% / 50.0%`（※ `setupPanel` は `new GameObject("accelerate_panel").transform` 制約）
- [x] `Avalon` — `AvalonRole` `100.0% / 100.0%`
  - [x] `Assassin` — `91.0% / 68.8%`（`Handler` `100.0% / 100.0%`）
  - [x] `Marlin` — `80.0% / 70.6%`
- [x] `Barter` — `Manager` `100.0% / 100.0%`, `Role` `87.3% / 71.4%`
- [x] `Buddy` — `Manager` `100.0% / 100.0%`, `Role` `84.4% / 69.1%`
- [x] `Guesser` — `Manager` `100.0% / 100.0%`, `Role` `98.5% / 85.4%`, `GuesserCombRoleProvider` `97.9% / 93.8%`
- [x] `HeroAcademia` — `Role` `89.4% / 79.6%`（※ `UpdateVigilante` ループ内カウント不具合あり）
  - [x] `Hero` — `89.0% / 76.3%`（`Handler` `100.0% / 83.3%`）
  - [x] `Villain` — `94.4% / 80.8%`（`Handler` `100.0% / 75.0%`）
  - [x] `Vigilante` — `76.4% / 48.4%`（`Handler` `100.0% / 50.0%`）
- [x] `InvestigatorOffice` — `Manager` `100.0% / 100.0%`
  - [x] `Investigator` — `80.9% / 57.8%`
  - [x] `Assistant` — `87.7% / 77.8%`
  - [x] `InvestigatorApprentice` — `81.5% / 67.3%`
- [x] `Kids` — `100.0% / 83.3%`
  - [x] `Delinquent` — `82.3% / 60.0%`
  - [x] `Wisp` — `93.0% / 90.6%`
- [x] `Lover` — `Manager` `100.0% / 100.0%`, `Role` `90.6% / 84.9%`
- [x] `Mover` — `Manager` `100.0% / 100.0%`, `Role` `84.9% / 65.0%`
- [x] `Sharer` — `Manager` `100.0% / 100.0%`, `Role` `94.4% / 77.6%`
- [x] `Skater` — `Manager` `100.0% / 100.0%`, `Role` `83.7% / 50.0%`
- [x] `Supporter` — `Manager` `100.0% / 100.0%`, `Role` `95.3% / 80.4%`
- [x] `Traitor` — `Manager` `91.2% / 90.0%`, `Role` `80.5% / 70.7%`

## Host / ラッパー

- [x] `Xion` — `Xion.cs` `60.5% / 50.0%`（partial UI/Button/Keyboard/RpcOps は未網羅）
- [x] `VanillaRoleWrapper` — `98.3% / 91.3%`
- [x] `VanillaGhostRoleWrapper`（テスト実装済）

## モック制約・未到達（80%未満の主な残件）

### ヘッドレス IL2CPP / モック制約による未到達
- **`new GameObject(...).transform`（`NotImplementedException`）**:
  - `Mery.Camp` (`Mery` `69.2% / 50.0%`)
  - `Raider.Gui` (`Raider` `78.7% / 52.9%`, `SimpleButton` 制約含む)
  - `Slime.setPlayerSpriteToConsole` (`Slime` `70.6% / 41.2%`)
  - `Teleporter.SetPortal` / `setPartFromMapJsonInfo` (`Teleporter` `52.5% / 14.3%`, `Behavior` は `100.0% / 100.0%`)
  - `Hypnotist` パーツ設置 (`Hypnotist` `60.1% / 50.5%`, `Doll` `31.2% / 27.8%`, `DollStatus` `100.0% / 100.0%`)
  - `Mastermind.IntroEndSetUp` (`Mastermind` `80.6% / 73.5%`)
  - `Accelerator.setupPanel` (`AcceleratorRole` `60.0% / 50.0%`, `Manager` / `Status` は `100.0% / 100.0%`)
- **`ExtremeMultiModalAbilityButton` の `get_transform()`**:
  - `Summoner.CreateAbility` (`Summoner` `74.9% / 75.9%`)
- **`MapOptions.set_Mode` 未実装**:
  - `Supervisor.UseAbility` (`Supervisor` `81.9% / 90.0%`, Skip 登録済)
- **`DynamicAdapter` `TypeLoadException`（`TryCast<NormalPlayerTask>`）**:
  - `SnatcherAbilityHandler` (`Snatcher` `100.0% / 50.0%`, `Handler` `60.5% / 57.1%`)
- **`GameObject` / `AssetBundle` 多数依存**:
  - `Scavenger` 4 武器クラス（`Sword` / `Flame` / `BeamSaber` / `Gun`, `Scavenger` 本体 `25.0% / 0.0%`）

### 未深掘り・低カバレッジ残件（80%未満）
- **Crewmate**: `BodyGuard` (`52.0%`), `Carpenter` (`51.6%`), `Delusioner` (`61.1%`), `Itako` (`68.2%`), `Jailer` (`72.1%`), `Yardbird` (`67.9%`), `Resurrecter` (`71.1%`), `Charger` (`75.8%`)
- **Impostor**: `FlasherRole` (`59.7%`, `Handler` `82.0% / 79.3%`), `RemoteKillerRole` (`39.2%`, `Purge` `73.3%`, `Rob` `70.6%`)
- **Liberal**: `Addict` (`47.3%`), `Delta` (`67.5%`), `Embezzle` (`54.1%`), `Encloser` (`74.0%`, `Polygon` `89.5% / 88.0%`), `Martyr` (`50.0%`)
- **Combination / 派生 Neutral**: `Vigilante` (`76.4%`), `GuesserNormalRoleProvider` (`72.6%`), `Sidekick` (`45.7%`), `Shepherd` (`30.7%`), `Furry` (`15.4%`), `Servant` (`34.4%`), `Knight` (`24.7%`), `Pawn` (`34.9%`), `Intimate` (`31.2%`), `Surrogator` (`26.4%`)
- **Host**: `Xion` partial UI/Button/Keyboard/RpcOps 群（`Xion.cs` `60.5% / 50.0%`）

## 既知の本番コード不具合（未修正・報告のみ）

1. **`HeroAcademia.UpdateVigilante`**（[HeroAcademia.cs](../../ExtremeRoles/Roles/Combination/HeroAcademia/HeroAcademia.cs)）
   - 判定ループ内で `crewNum` / `impNum` を加算しながら同じループ内で `Vigilante` 条件を判定している。
   - 影響: プレイヤー走査順によって判定結果がぶれる可能性がある。
2. ~~**`Psychic`**（[Psychic.cs](../../ExtremeRoles/Roles/Solo/Crewmate/Psychic.cs)）~~（修正済）
   - `TeamCounter.Deserialize`（79〜89 行目付近）が `readNum` 分ループせず 1 roleId のみ読込。
   - `AlivePlayerCounter` は `Serialize`（111〜116, 161〜166 行目付近）が `{ Neutral, Impostor, Liberal }` 順で書くのに対し、`Deserialize`（169〜178 行目付近）が `{ Impostor, Neutral }` 順で読み込む。
   - 影響: 同期データ復元時に `Impostor` と `Neutral` のカウントが入れ替わり、`Liberal` 陣営と複数 roleId が欠落する。
3. **`Eater.RoleSpecificInit`**（[Eater.cs](../../ExtremeRoles/Roles/Solo/Neutral/Eater.cs)）
   - `RoleSpecificInit()` 内で `AbilityCount` を `halfPlayerNum` に制限しているが、直後に呼ばれる `RoleAbilityInit()` がオプション値で上書きする。
   - さらに 369〜370 行目付近で `this.killEatActiveCoolTimeReduceRate` が `EaterOption.KillEatActiveCoolTimeReduceRate` ではなく `EaterOption.KillEatCoolTimePenalty` を参照している。
   - 影響: プレイヤー人数に応じた能力回数上限が反映されない。またキル後アクティブクール短縮率が誤ったオプション値で計算される。
4. **`Umbrer.isInfectOtherPlayer`**（[Umbrer.cs](../../ExtremeRoles/Roles/Solo/Neutral/Umbrer.cs) 383 行目付近）
   - `(playerInfo.PlayerId != sourcePlayerId || playerInfo.PlayerId != rolePlayerId)` と `||` になっており、意図された `&&` ではない。
   - 影響: `sourcePlayerId != rolePlayerId` のとき条件が常に真となり、除外対象がフィルタされない。
5. **`Miner.removeMine`**（[Miner.cs](../../ExtremeRoles/Roles/Solo/Neutral/Miner.cs) 138 行目付近）
   - `Update()` から `mine == null` のときに `removeMine` が呼ばれる経路があるが、`Object.Destroy(mine.gameObject)` を null チェックなしで実行している。
   - 影響: `mine` が既に破棄済み／null の場合に `NullReferenceException` が発生する可能性がある。
6. **`Shooter.RoleSpecificInit`**（[Shooter.cs](../../ExtremeRoles/Roles/Solo/Impostor/Shooter.cs) 465〜467 行目付近）
   - `this.isNoneAwakeWhenShoot = this.isAwake = this.isAwake || ...` の連鎖代入になっており、オプション値ではなく `this.isAwake` の評価結果で上書きされる。
   - 影響: `NoneAwakeWhenShoot` オプション設定が効かず、覚醒状態に応じて誤った値がセットされる。
7. **`Smasher.UseAbility`**（[Smasher.cs](../../ExtremeRoles/Roles/Solo/Impostor/Smasher.cs) 70〜100 行目付近）
   - `KillResult.BlockedToBodyguard` 分岐が `this.prevKillCool = PlayerControl.LocalPlayer.killTimer;` の代入より前に `featKillPenalty(killer)` を呼ぶ。
   - 影響: 初回は `prevKillCool == 0f`、2 回目以降は前回成功時の古い `prevKillCool` で `killer.killTimer` が上書きされる。
8. **`HeroAcademiaRole.RpcUpdateVigilante`**（[HeroAcademia.cs](../../ExtremeRoles/Roles/Combination/HeroAcademia/HeroAcademia.cs) 268〜279 行目付近）
   - `Command.UpdateVigilante` を送るべき箇所で `caller.WriteByte((byte)Command.UpdateHero);` を書き込んでいる。
   - 影響: リモートクライアント側で `UpdateVigilante` ではなく `UpdateHero` として処理される。
9. **`DeepOne.ModifiedVote` / `GetModdedVoteInfo`**（[DeepOne.cs](../../ExtremeRoles/Roles/Solo/Neutral/DeepOne.cs) 212〜235 行目付近）
   - `if (this.status is null || this.status.IsBlockExile || ...)` と条件が反転している（`IsBlockExile` はカエル 2 匹以上で `true`）。
   - 影響: 追放防御が有効なときに早期 return し、無効なときに追放票を削除・相殺する。
10. **`Umbrer.removeToHashSet`**（[Umbrer.cs](../../ExtremeRoles/Roles/Solo/Neutral/Umbrer.cs) 85〜105 行目付近）
    - 引数 `ref HashSet<byte> cont` ではなく常に `this.firstStage` を走査している。
    - 影響: `finalStage` の死亡・切断プレイヤーが掃除されない。
11. ~~**`Magician.UseAbility`**（[Magician.cs](../../ExtremeRoles/Roles/Solo/Impostor/Magician.cs) 111〜116 行目付近）~~（修正済）
    - 非重複モード（`DupeTeleportTarget == false`）で `teleportPlayer = teleportPlayer.OrderBy(x => RandomGenerator.Instance.Next());` を実体化せず、`ElementAtOrDefault(item.index)` のたびに再ソートしている。
    - 影響: 非重複設定でも同一プレイヤーが重複抽選され、別プレイヤーがテレポートされない。
