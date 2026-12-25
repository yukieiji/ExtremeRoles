# 役職ユニットテスト未実装チェックリスト

`ExtremeRoles/Roles`・`ExtremeRoles/GhostRoles` と `ExtremeRoles.UnitTest` の突合に基づく未実装一覧。

> [!IMPORTANT]
> 作業開始時は `develop/v2027.1.27-NewWave` ブランチから `Skills` と `.mockbuilder` を持ってきて作業すること。

## Solo - Crewmate（15役職）

- [x] `Forestaller`
- [x] `Moderator`
- [x] `Neet`
- [x] `Opener`
- [x] `Photographer`
- [x] `Psychic`
- [x] `Resurrecter`
- [x] `Sheriff`
- [ ] `SpecialCrew`（対象外: 固有オプション・固有ロジックなし、`CreateSpecificOption`/`RoleSpecificInit` が空実装）
- [x] `Summoner`（※ `CreateAbility` / `marking` / `summon` は AssetBundle 読込のため対象外）
- [x] `Supervisor`（※ `UseAbility` はモック環境の `MapOptions.set_Mode` 未実装のため Skip）
- [x] `Survivor`
- [x] `Teleporter`（※ `CreateAbility` / `SetPortal` は AssetBundle / MonoBehaviour 依存のため対象外）
- [x] `Watchdog`
- [x] `Whisper`

## Solo - Impostor（32役職 + 派生1）

- [x] `AssaultMaster`
- [x] `Bomber`
- [x] `BountyHunter`
- [x] `Boxer`（※ `CreateAbility` は AssetBundle 読込のため対象外）
- [x] `Carrier`
- [x] `Commander`
- [x] `Cracker`
- [x] `Crewshroom`
- [x] `Evolver`
- [x] `Faker`（※ `CreateAbility` は AssetBundle 読込のため対象外）
- [x] `Glitch`（※ `CreateAbility` は AssetBundle 読込のため対象外）
- [x] `Hijacker`（※ `CreateAbility` は AssetBundle 読込のため対象外）
- [x] `Hypnotist`
  - [x] `Doll`（※ `HypnotistTests` にて `FeatMapModuleAccess`・`DollStatus` 検証済）
- [x] `LastWolf`
- [x] `Legislator`
- [x] `Magician`
- [x] `Mery`（※ `CreateAbility` / `Camp` は AssetBundle 読込のため対象外）
- [x] `OverLoader`
- [x] `Painter`
- [x] `PsychoKiller`
- [x] `Raider`（※ `CreateAbility` / `Gui` は AssetBundle 読込のため対象外）
- [x] `SandWorm`
- [x] `Scavenger`（※ `CreateAbility` / 武器各クラスは AssetBundle 読込のため対象外）
- [x] `Shooter`
- [x] `SlaveDriver`
- [x] `Slime`（※ `CreateAbility` は AssetBundle 読込のため対象外）
- [x] `Smasher`
- [ ] `SpecialImpostor`（対象外: 固有オプション・固有ロジックなし、`CreateSpecificOption`/`RoleSpecificInit` が空実装）
- [x] `Terorist`
- [x] `Thief`（※ `CreateAbility` / `AddEffect` は AssetBundle・VideoClip 読込のため対象外）
- [x] `TimeBreaker`（※ `CreateAbility` は AssetBundle 読込のため対象外）
- [x] `UnderWarper`
- [x] `Zombie`（※ `CreateAbility` / `setMagicCircle` は AssetBundle・VideoClip 読込のため対象外）

## Solo - Neutral（19グループ / 派生含む28役職）

- [x] `Alice`
- [x] `Artist`
- [x] `Eater`（※ `CreateAbility` は AssetBundle 読込のため対象外）
- [x] `Hatter`（※ `HatterWinCheckerTests` のみ存在）
- [x] `Heretic`
- [x] `IronMate`
- [x] `Jackal`
  - [x] `Sidekick`（※ `JackalTests` にて `SidekickStatus` 生成・`Parent` 検証済）
  - [x] `Shepherd`（※ `JackalTests` にて `ShepherdStatus` 生成確認済）
  - [x] `Furry`（※ `JackalTests` にて `FurryStatus` 生成確認済）
- [x] `Jester`
- [x] `Madmate`
- [x] `Miner`
- [x] `Missionary`
- [x] `Monika`（※ `MonikaAliveWinCheckerTests` / `MonikaLoveTargetMeetingTests` のみ存在）
- [x] `Queen`
  - [x] `Servant`（※ `QueenTests` にて `ServantStatus` 生成・`Parent` 検証済）
  - [x] `Knight`（※ `QueenTests` にて `KnightStatus` 生成確認済）
  - [x] `Pawn`（※ `QueenTests` にて `PawnStatus` 生成確認済）
- [x] `TaskMaster`
- [x] `TotoCalcio`
- [x] `Tucker`
  - [ ] `Chimera`（未実装: `TuckerTests` は親 `TuckerRole` のみ検証、`ChimeraRole` / `ChimeraStatus` 単体テスト未追加）
- [x] `Umbrer`
- [x] `Yandere`（※ `YandereWinCheckerTests` のみ存在）
  - [x] `Intimate`（※ `YandereTests` にて `IntimateStatus` 生成確認済）
  - [x] `Surrogator`（※ `YandereTests` にて `SurrogatorStatus` 生成確認済）
- [x] `Yoko`

## Solo - Liberal（6役職）

- [x] `Dove`
- [x] `Leader`
- [x] `Militant`
- [x] `Snatcher`
- [x] `SpecialDove`
- [x] `SpecialMilitant`

## Combination（14コンビネーション）

- [x] `Accelerator`
- [x] `Avalon`（※ `AssassinAssassinateTargetMeetingTests` のみ存在）
  - [x] `Assassin`（※ `AvalonTests` にて登録・ID 検証済、`AssassinAssassinateTargetMeetingTests` 実装済）
  - [x] `Marlin`（※ `AvalonTests` にて登録・ID 検証済）
- [x] `Barter`
- [x] `Buddy`
- [x] `Guesser`（※ `GuesserManager` オプション生成テスト追加済、`Guesser*Provider` / `GuesserRoleInfo*` の補助クラス5件実装済）
- [x] `HeroAcademia`（※ `VigilanteWinCheckerTests` のみ存在）
  - [x] `Hero`（※ `HeroAcademiaTests` にて登録検証済）
  - [x] `Villain`（※ `HeroAcademiaTests` にて登録検証済）
  - [x] `Vigilante`（※ `HeroAcademiaTests` にて登録検証済、`VigilanteWinCheckerTests` 実装済）
- [x] `InvestigatorOffice`
  - [x] `Investigator`（※ `InvestigatorOfficeTests` にて登録検証済）
  - [x] `Assistant`（※ `InvestigatorOfficeTests` にて登録検証済）
  - [ ] `InvestigatorApprentice`（未実装: `InvestigatorOfficeManager.Roles` 外のため単体テスト未追加）
- [x] `Kids`（※ `KidsWinCheckerTests` のみ存在）
  - [x] `Delinquent`（※ `KidsTests` にて登録検証済）
  - [ ] `Wisp`（GhostRole、未実装: `Kids.Roles` 外のため単体テスト未追加）
- [x] `Lover`（※ `LoverWinCheckerTests` + `LoverManager` テスト）
- [x] `Mover`
- [x] `Sharer`
- [x] `Skater`
- [x] `Supporter`
- [x] `Traitor`

## Host / GhostRoles / ラッパー

- [x] `Xion`（Solo - Host）
- [x] `VanillaRoleWrapper`
- [x] `VanillaGhostRoleWrapper`

> 単独の GhostRoles 8役職（`Faunus`, `Poltergeist`, `Shutter`, `Doppelganger`, `Igniter`, `SaboEvil`, `Ventgeist`, `Foras`）はすべて実装済。

## 補足（役職本体テスト実装済・個別ファイル未分離の補助クラス）

- [ ] `InvisibleStatusModel`（`ExtremeRoles/Roles/Solo/Crewmate/Invisible` — 対象外: 読取専用プロパティ 2 つのみ、CC=1 のデータ保持クラス）
- [x] `TracerAbility`（`ExtremeRoles/Roles/Solo/Impostor/Tracer` ※ 生存ターゲット時の `createArrow` は `Arrow` / `Prefab.Text` / `fontMaterial` 依存のため対象外）
