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
- [ ] `Hypnotist`
  - [ ] `Doll`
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

- [ ] `Alice`
- [x] `Artist`
- [x] `Eater`（※ `CreateAbility` は AssetBundle 読込のため対象外）
- [x] `Hatter`（※ `HatterWinCheckerTests` のみ存在）
- [x] `Heretic`
- [ ] `IronMate`
- [ ] `Jackal`
  - [ ] `Sidekick`
  - [ ] `Shepherd`
  - [ ] `Furry`
- [ ] `Jester`
- [ ] `Madmate`
- [ ] `Miner`
- [ ] `Missionary`
- [ ] `Monika`（※ `MonikaAliveWinCheckerTests` / `MonikaLoveTargetMeetingTests` のみ存在）
- [ ] `Queen`
  - [ ] `Servant`
  - [ ] `Knight`
  - [ ] `Pawn`
- [ ] `TaskMaster`
- [ ] `TotoCalcio`
- [ ] `Tucker`
  - [ ] `Chimera`
- [ ] `Umbrer`
- [ ] `Yandere`（※ `YandereWinCheckerTests` のみ存在）
  - [ ] `Intimate`
  - [ ] `Surrogator`
- [ ] `Yoko`

## Solo - Liberal（6役職）

- [ ] `Dove`
- [ ] `Leader`
- [ ] `Militant`
- [ ] `Snatcher`
- [ ] `SpecialDove`
- [ ] `SpecialMilitant`

## Combination（14コンビネーション）

- [ ] `Accelerator`
- [ ] `Avalon`（※ `AssassinAssassinateTargetMeetingTests` のみ存在）
  - [ ] `Assassin`
  - [ ] `Marlin`
- [ ] `Barter`
- [ ] `Buddy`
- [ ] `Guesser`（※ 本体未実装。`Guesser*Provider` / `GuesserRoleInfo*` の補助クラス5件のみ実装済）
- [ ] `HeroAcademia`（※ `VigilanteWinCheckerTests` のみ存在）
  - [ ] `Hero`
  - [ ] `Villain`
  - [ ] `Vigilante`
- [ ] `InvestigatorOffice`
  - [ ] `Investigator`
  - [ ] `Assistant`
  - [ ] `InvestigatorApprentice`
- [ ] `Kids`（※ `KidsWinCheckerTests` のみ存在）
  - [ ] `Delinquent`
  - [ ] `Wisp`（GhostRole）
- [ ] `Lover`（※ `LoverWinCheckerTests` のみ存在）
- [ ] `Mover`
- [ ] `Sharer`
- [ ] `Skater`
- [ ] `Supporter`
- [ ] `Traitor`

## Host / GhostRoles / ラッパー

- [ ] `Xion`（Solo - Host）
- [ ] `VanillaRoleWrapper`
- [ ] `VanillaGhostRoleWrapper`

> 単独の GhostRoles 8役職（`Faunus`, `Poltergeist`, `Shutter`, `Doppelganger`, `Igniter`, `SaboEvil`, `Ventgeist`, `Foras`）はすべて実装済。

## 補足（役職本体テスト実装済・個別ファイル未分離の補助クラス）

- [ ] `InvisibleStatusModel`（`ExtremeRoles/Roles/Solo/Crewmate/Invisible`）
- [ ] `TracerAbility`（`ExtremeRoles/Roles/Solo/Impostor/Tracer`）
