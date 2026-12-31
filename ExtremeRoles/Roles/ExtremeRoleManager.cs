using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Diagnostics.CodeAnalysis;

using AmongUs.GameOptions;
using Microsoft.Extensions.DependencyInjection;


using ExtremeRoles.Module.Event;
using ExtremeRoles.Module.GameResult;
using ExtremeRoles.Module.Interface;
using ExtremeRoles.Module.RoleAssign;
using ExtremeRoles.Roles.API;
using ExtremeRoles.Roles.API.Interface;
using ExtremeRoles.Roles.Combination;
using ExtremeRoles.Roles.Combination.Avalon;
using ExtremeRoles.Roles.Combination.Barter;
using ExtremeRoles.Roles.Combination.Entangle;
using ExtremeRoles.Roles.Combination.Guesser;
using ExtremeRoles.Roles.Combination.HeroAcademia;
using ExtremeRoles.Roles.Combination.InvestigatorOffice;
using ExtremeRoles.Roles.Solo.Crewmate;
using ExtremeRoles.Roles.Solo.Crewmate.Exorcist;
using ExtremeRoles.Roles.Solo.Liberal;
using ExtremeRoles.Roles.Solo.Crewmate.CatPilgrim;
using ExtremeRoles.Roles.Solo.Crewmate.Delusioner;
using ExtremeRoles.Roles.Solo.Crewmate.Fencer;
using ExtremeRoles.Roles.Solo.Crewmate.Invisible;
using ExtremeRoles.Roles.Solo.Crewmate.Loner;
using ExtremeRoles.Roles.Solo.Crewmate.TimeMaster;
using ExtremeRoles.Roles.Solo.Host;
using ExtremeRoles.Roles.Solo.Impostor;
using ExtremeRoles.Roles.Solo.Impostor.Darkpointer;
using ExtremeRoles.Roles.Solo.Impostor.Nullifier;
using ExtremeRoles.Roles.Solo.Impostor.Flasher;
using ExtremeRoles.Roles.Solo.Impostor.RemoteKiller;
using ExtremeRoles.Roles.Solo.Impostor.Retaliator;
using ExtremeRoles.Roles.Solo.Impostor.Tracer;
using ExtremeRoles.Roles.Solo.Neutral;
using ExtremeRoles.Roles.Solo.Neutral.IronMate;
using ExtremeRoles.Roles.Solo.Neutral.Jackal;
using ExtremeRoles.Roles.Solo.Neutral.Missionary;
using ExtremeRoles.Roles.Solo.Neutral.Madmate;
using ExtremeRoles.Roles.Solo.Neutral.Queen;
using ExtremeRoles.Roles.Solo.Neutral.Tucker;
using ExtremeRoles.Roles.Solo.Neutral.Yandere;
using ExtremeRoles.Roles.Solo.Neutral.Yoko;
using ExtremeRoles.Roles.Solo.Liberal.Encloser;
using ExtremeRoles.Roles.Solo.Neutral.FemmeFatale;


namespace ExtremeRoles.Roles;

#nullable enable

public enum ExtremeRoleId : int
{
    Null = -100,
    VanillaRole = 50,

    Assassin,
    Marlin,
    Lover,
    Supporter,
    Hero,
    Villain,
    Vigilante,
    Investigator,
    Assistant,
    InvestigatorApprentice,
    Sharer,
    Guesser,
    Delinquent,
    Buddy,
    Mover,
	Accelerator,
	Skater,
	Barter,
	Entangle,

	SpecialCrew,
    Sheriff,
    Maintainer,
    Neet,
    Watchdog,
    Supervisor,
    BodyGuard,
    Whisper,
    TimeMaster,
    Agency,
    Bakary,
    CurseMaker,
    Fencer,
    Opener,
    Carpenter,
    Survivor,
    Captain,
    Photographer,
    Delusioner,
    Resurrecter,
    Gambler,
    Teleporter,
	Moderator,
	Psychic,
	Bait,
	Jailer,
	Yardbird,
	Summoner,
	Exorcist,
	Loner,
	CEO,
	Echo,
	Inspector,
	Itako,
	Screamer,
	Logger,
	Charger,
	Mayor,
	Forestaller,
	Scanner,
	Invisible,
	CatPilgrim,

	SpecialImpostor,
    Evolver,
    Carrier,
    PsychoKiller,
    BountyHunter,
    Painter,
    Faker,
    OverLoader,
    Cracker,
    Bomber,
    Mery,
    SlaveDriver,
    SandWorm,
    Smasher,
    AssaultMaster,
    Shooter,
    LastWolf,
    Commander,
    Hypnotist,
    UnderWarper,
    Magician,
    Slime,
    Zombie,
	Thief,
	Crewshroom,
	Terorist,
	Raider,
	Glitch,
	Hijacker,
	TimeBreaker,
	Scavenger,
	Boxer,
	Legislator,
	RemoteKiller,
	YoYo,
	Blackmailer,
	Retaliator,
	Flasher,
	Darkpointer,
	Nullifier,
	Tracer,

	Alice,
    Jackal,
    Sidekick,
    TaskMaster,
    Missionary,
    Jester,
    Yandere,
    Yoko,
    Totocalcio,
    Miner,
    Eater,
    Traitor,
    Queen,
    Servant,
    Madmate,
    Umbrer,
    Doll,
	Hatter,
	Artist,
	Lawbreaker,
	Tucker,
	Chimera,
	IronMate,
	Monika,
	Heretic,
	Shepherd,
	Furry,
	Intimate,
	Surrogator,
	Knight,
	Pawn,
	Punisher,
	Imitater,
	Mastermind,
	DeepOne,
	FemmeFatale,
	Jose,

	Leader,
	Dove,
	Militant,
	SpecialDove,
	SpecialMilitant,
	Embezzle,
	Addict,
	Martyr,
	Encloser,
	Scapeactor,
	Delta,
	Snatcher,
	Junker,

	Xion,
}

public enum CombinationRoleType : byte
{
    Avalon,
    HeroAca,
    InvestigatorOffice,
    Kids,

    Lover,
    Buddy,

    Sharer,

    Supporter,
    Guesser,
    Mover,
	Accelerator,
	Skater,
	Barter,
	Entangle,

	Traitor,
}

public enum RoleGameOverReason
{
    AssassinationMarin = 20,
	TeroristoTeroWithShip,

    AliceKilledByImposter,
    AliceKillAllOther,

    JackalKillAllOther,

    LoverKillAllOther,
    ShipFallInLove,

    TaskMasterGoHome,

    MissionaryAllAgainstGod,

    JesterMeetingFavorite,

    YandereKillAllOther,
    YandereShipJustForTwo,

    VigilanteKillAllOther,
    VigilanteNewIdealWorld,

    YokoAllDeceive,

    MinerExplodeEverything,

    EaterAllEatInTheShip,
    EaterAliveAlone,

    TraitorKillAllOther,

    QueenKillAllOther,

    UmbrerBiohazard,

    KidsTooBigHomeAlone,
    KidsAliveAlone,

	HatterEndlessTeaTime,
	HatterTeaPartyTime,

	ArtistShipToArt,

	TuckerShipIsExperimentStation,

	MonikaThisGameIsMine,
	MonikaIamTheOnlyOne,

	PunisherKilledImpostor,
	PunisherKillAllOther,

	MastermindDeathGame,

	DeepOneBecomeGod,

	AllJackalWin,
	AllYandereWin,
	AllQueenWin,

	LiberalRevolution,

	UnKnown = 100,

	FemmeFataleKillAllOther,
}

public enum NeutralSeparateTeam
{
	None = -100,

    Jackal = 0,
    Alice,
    Lover,
    Missionary,
    Yandere,
    Vigilante,
    Miner,
    Eater,
    Traitor,
    Queen,
    Kids,
	Tucker,
	Monika,
	Punisher,

	JackalSub,
	YandereSub,
	QueenSub,

	FemmeFatale,
}

public static class ExtremeRoleManager
{
    public const int OptionOffsetPerRole = 200;

	// Id空間確保のため通常役職の最初のスペクル分減らす
	public const int RoleCategoryIdOffset = 200;
	private const int conbRoleIdOffset = 1000;

	public static readonly IReadOnlySet<ExtremeRoleId> SpecialWinCheckRole = new HashSet<ExtremeRoleId>()
    {
        ExtremeRoleId.Lover,
        ExtremeRoleId.Vigilante,
        ExtremeRoleId.Delinquent,

		ExtremeRoleId.Yandere,
		ExtremeRoleId.Hatter,
		ExtremeRoleId.Monika,
		ExtremeRoleId.Mastermind,
	};

    public static readonly ImmutableDictionary<int, SingleRoleBase> NormalRole =
		new Dictionary<int, SingleRoleBase>()
        {
            {(int)ExtremeRoleId.SpecialCrew , new SpecialCrew()},
            {(int)ExtremeRoleId.Sheriff     , new Sheriff()},
            {(int)ExtremeRoleId.Maintainer  , new Maintainer()},
            {(int)ExtremeRoleId.Neet        , new Neet()},
            {(int)ExtremeRoleId.Watchdog    , new Watchdog()},
            {(int)ExtremeRoleId.Supervisor  , new Supervisor()},
            {(int)ExtremeRoleId.BodyGuard   , new BodyGuard()},
            {(int)ExtremeRoleId.Whisper     , new Whisper()},
            {(int)ExtremeRoleId.TimeMaster  , new TimeMasterRole()},
            {(int)ExtremeRoleId.Agency      , new Agency()},
            {(int)ExtremeRoleId.Bakary      , new Bakary()},
            {(int)ExtremeRoleId.CurseMaker  , new CurseMaker()},
            {(int)ExtremeRoleId.Fencer      , new FencerRole()},
            {(int)ExtremeRoleId.Opener      , new Opener()},
            {(int)ExtremeRoleId.Carpenter   , new Carpenter()},
            {(int)ExtremeRoleId.Survivor    , new Survivor()},
            {(int)ExtremeRoleId.Captain     , new Captain()},
            {(int)ExtremeRoleId.Photographer, new Photographer()},
            {(int)ExtremeRoleId.Delusioner  , new DelusionerRole()},
            {(int)ExtremeRoleId.Resurrecter , new Resurrecter()},
            {(int)ExtremeRoleId.Gambler     , new Gambler()},
            {(int)ExtremeRoleId.Teleporter  , new Teleporter()},
			{(int)ExtremeRoleId.Moderator   , new Moderator()},
			{(int)ExtremeRoleId.Psychic     , new Psychic()},
			{(int)ExtremeRoleId.Bait        , new Bait()},
			{(int)ExtremeRoleId.Jailer      , new Jailer()},
			{(int)ExtremeRoleId.Summoner    , new Summoner()},
			{(int)ExtremeRoleId.Exorcist    , new ExorcistRole()},
			{(int)ExtremeRoleId.Loner       , new LonerRole()},
			{(int)ExtremeRoleId.CEO         , new CEO()},
			{(int)ExtremeRoleId.Echo        , new Echo()},
			{(int)ExtremeRoleId.Inspector   , new Inspector()},
			{(int)ExtremeRoleId.Itako       , new ItakoRole()},
			{(int)ExtremeRoleId.Screamer    , new Screamer()},
			{(int)ExtremeRoleId.Logger      , new LoggerRole()},
			{(int)ExtremeRoleId.Charger     , new Charger()},
			{(int)ExtremeRoleId.Mayor       , new Mayor()},
			{(int)ExtremeRoleId.Forestaller , new Forestaller()},
			{(int)ExtremeRoleId.Scanner     , new ScannerRole()},
			{(int)ExtremeRoleId.Invisible   , new InvisibleRole()},
			{(int)ExtremeRoleId.CatPilgrim  , new CatPilgrimRole()},

			{(int)ExtremeRoleId.SpecialImpostor, new SpecialImpostor()},
            {(int)ExtremeRoleId.Evolver        , new Evolver()},
            {(int)ExtremeRoleId.Carrier        , new Carrier()},
            {(int)ExtremeRoleId.PsychoKiller   , new PsychoKiller()},
            {(int)ExtremeRoleId.BountyHunter   , new BountyHunter()},
            {(int)ExtremeRoleId.Painter        , new Painter()},
            {(int)ExtremeRoleId.Faker          , new Faker()},
            {(int)ExtremeRoleId.OverLoader     , new OverLoader()},
            {(int)ExtremeRoleId.Cracker        , new Cracker()},
            {(int)ExtremeRoleId.Bomber         , new Bomber()},
            {(int)ExtremeRoleId.Mery           , new Mery()},
            {(int)ExtremeRoleId.SlaveDriver    , new SlaveDriver()},
            {(int)ExtremeRoleId.SandWorm       , new SandWorm()},
            {(int)ExtremeRoleId.Smasher        , new Smasher()},
            {(int)ExtremeRoleId.AssaultMaster  , new AssaultMaster()},
            {(int)ExtremeRoleId.Shooter        , new Shooter()},
            {(int)ExtremeRoleId.LastWolf       , new LastWolf()},
            {(int)ExtremeRoleId.Commander      , new Commander()},
            {(int)ExtremeRoleId.Hypnotist      , new Hypnotist()},
            {(int)ExtremeRoleId.UnderWarper    , new UnderWarper()},
            {(int)ExtremeRoleId.Magician       , new Magician()},
            {(int)ExtremeRoleId.Slime          , new Slime()},
            {(int)ExtremeRoleId.Zombie         , new Zombie()},
			{(int)ExtremeRoleId.Thief          , new Thief()},
			{(int)ExtremeRoleId.Crewshroom     , new Crewshroom()},
			{(int)ExtremeRoleId.Terorist       , new Terorist()},
			{(int)ExtremeRoleId.Raider         , new Raider()},
			{(int)ExtremeRoleId.Glitch         , new Glitch()},
			{(int)ExtremeRoleId.Hijacker       , new Hijacker()},
			{(int)ExtremeRoleId.TimeBreaker    , new TimeBreaker()},
			{(int)ExtremeRoleId.Scavenger      , new Scavenger()},
			{(int)ExtremeRoleId.Boxer          , new Boxer()},
			{(int)ExtremeRoleId.Legislator     , new Legislator()},
			{(int)ExtremeRoleId.RemoteKiller   , new RemoteKillerRole()},
			{(int)ExtremeRoleId.YoYo           , new YoYo()},
			{(int)ExtremeRoleId.Blackmailer    , new Blackmailer()},
			{(int)ExtremeRoleId.Retaliator     , new RetaliatorRole()},
			{(int)ExtremeRoleId.Flasher        , new FlasherRole()},
			{(int)ExtremeRoleId.Darkpointer    , new DarkpointerRole()},
			{(int)ExtremeRoleId.Nullifier      , new NullifierRole()},
			{(int)ExtremeRoleId.Tracer         , new TracerRole()},

			{(int)ExtremeRoleId.Alice      , new Alice()},
            {(int)ExtremeRoleId.Jackal     , new JackalRole()},
            {(int)ExtremeRoleId.TaskMaster , new TaskMaster()},
            {(int)ExtremeRoleId.Missionary , new MissionaryRole()},
            {(int)ExtremeRoleId.Jester     , new Jester()},
            {(int)ExtremeRoleId.Yandere    , new YandereRole()},
            {(int)ExtremeRoleId.Yoko       , new YokoRole()},
            {(int)ExtremeRoleId.Totocalcio , new Totocalcio()},
            {(int)ExtremeRoleId.Miner      , new Miner()},
            {(int)ExtremeRoleId.Eater      , new Eater()},
            {(int)ExtremeRoleId.Queen      , new QueenRole()},
            {(int)ExtremeRoleId.Madmate    , new MadmateRole()},
            {(int)ExtremeRoleId.Umbrer     , new Umbrer()},
			{(int)ExtremeRoleId.Hatter     , new Hatter()},
			{(int)ExtremeRoleId.Artist     , new Artist()},
			{(int)ExtremeRoleId.Tucker     , new TuckerRole()},
			{(int)ExtremeRoleId.IronMate   , new IronMateRole()},
			{(int)ExtremeRoleId.Monika     , new Monika()},
			{(int)ExtremeRoleId.Heretic    , new Heretic()},
			{(int)ExtremeRoleId.Shepherd   , new ShepherdRole()},
			{(int)ExtremeRoleId.Furry      , new FurryRole()},
			{(int)ExtremeRoleId.Intimate   , new IntimateRole() },
			{(int)ExtremeRoleId.Surrogator , new SurrogatorRole()},
			{(int)ExtremeRoleId.Knight     , new KnightRole()},
			{(int)ExtremeRoleId.Pawn       , new PawnRole()},
			{(int)ExtremeRoleId.Punisher   , new Punisher()},
			{(int)ExtremeRoleId.Imitater   , new Imitater()},
			{(int)ExtremeRoleId.Mastermind , new Mastermind()},
			{(int)ExtremeRoleId.DeepOne    , new DeepOne()},
			{(int)ExtremeRoleId.FemmeFatale, new FemmeFataleRole()},

			{(int)ExtremeRoleId.SpecialDove    , new SpecialDove()},
			{(int)ExtremeRoleId.SpecialMilitant, new SpecialMilitant()},
			{(int)ExtremeRoleId.Embezzle       , new Embezzle()},
			{(int)ExtremeRoleId.Addict         , new Addict()},
			{(int)ExtremeRoleId.Martyr         , new Martyr()},
			{(int)ExtremeRoleId.Encloser       , new EncloserRole()},
			{(int)ExtremeRoleId.Scapeactor     , new Scapeactor()},
			{(int)ExtremeRoleId.Delta          , new Delta()},
			{(int)ExtremeRoleId.Snatcher       , new Snatcher()},
			{(int)ExtremeRoleId.Junker         , new Junker()},
		}.ToImmutableDictionary();

    public static readonly ImmutableDictionary<byte, CombinationRoleManagerBase> CombRole =
		new Dictionary<byte, CombinationRoleManagerBase>()
        {
            {(byte)CombinationRoleType.Avalon         , new AvalonRole()},
            {(byte)CombinationRoleType.HeroAca        , new HeroAcademiaRole()},
            {(byte)CombinationRoleType.InvestigatorOffice, new InvestigatorOfficeManager()},
            {(byte)CombinationRoleType.Kids           , new Kids()},
            {(byte)CombinationRoleType.Buddy          , new BuddyManager()},
            {(byte)CombinationRoleType.Lover          , new LoverManager()},
            {(byte)CombinationRoleType.Sharer         , new SharerManager()},
            {(byte)CombinationRoleType.Supporter      , new SupporterManager()},
            {(byte)CombinationRoleType.Guesser        , new GuesserManager()},
            {(byte)CombinationRoleType.Mover          , new MoverManager()},
			{(byte)CombinationRoleType.Accelerator    , new AcceleratorManager()},
			{(byte)CombinationRoleType.Skater         , new SkaterManager()},
			{(byte)CombinationRoleType.Barter         , new BarterManager()},
			{(byte)CombinationRoleType.Entangle       , new EntangleManager()},
			{(byte)CombinationRoleType.Traitor        , new TraitorManager()},
        }.ToImmutableDictionary();

    public static readonly Dictionary<byte, SingleRoleBase> GameRole = new();

    public static readonly IReadOnlySet<ExtremeRoleId> WinCheckDisableRole = new HashSet<ExtremeRoleId>()
    {
        ExtremeRoleId.Jackal,
        ExtremeRoleId.Assassin,
        ExtremeRoleId.Hero,
        ExtremeRoleId.Villain,
		ExtremeRoleId.Yoko,
		ExtremeRoleId.Chimera,
    };

    public enum ReplaceOperation : byte
    {
        ResetVanillaRole = 0,
        ForceReplaceToSidekick,
        SidekickToJackal,
        CreateServant,
		TargetToDoll,
		ForceReplaceToYardbird,
		BecomeLawbreaker,
		ForceRelaceToChimera,
		RemoveChimera,
		RebornJackal,
		ItakoInherit,
		ImitaterInherit,
		CreateJose,
		RemoveJose,
	}

	private static IRoleProvider? provider;

	public static int GetRoleGroupId(ExtremeRoleId roleId)
		=> RoleCategoryIdOffset + (int)roleId;

	public static int GetCombRoleGroupId(CombinationRoleType roleId)
		=> conbRoleIdOffset + (int)roleId;

	public static void CreateCombinationRoleOptions()
    {
        foreach (var role in CombRole.Values)
        {
			role.CreateRoleAllOption();
        }
    }

    public static void CreateNormalRoleOptions()
    {
        foreach (var role in NormalRole.Values)
        {
			role.CreateRoleAllOption();
        }
    }

    public static void Initialize()
    {
        GameRole.Clear();
        foreach (var role in CombRole.Values)
        {
            role.Initialize();
        }

        // 各種役職のリセット
        // シオンのリセット
        Xion.Purge();
        // ボディーガードのリセット
        BodyGuard.ResetAllShild();

        // APIのステータスのリセット
        API.Extension.State.RoleState.Reset();

    }

    public static bool IsDisableWinCheckRole(SingleRoleBase role)
    {
        bool mainRoleCheckResult = WinCheckDisableRole.Contains(role.Core.Id);
        if (role is MultiAssignRoleBase multiAssignRole &&
			multiAssignRole.AnotherRole is not null)
        {
			return
				mainRoleCheckResult ||
				WinCheckDisableRole.Contains(multiAssignRole.AnotherRole.Core.Id);
		}
        else
        {
			return mainRoleCheckResult;
        }
    }
	public static bool IsAliveWinNeutral(
		SingleRoleBase role, NetworkedPlayerInfo playerInfo)
		=> role.Core.Id switch
		{
			ExtremeRoleId.Neet => !(playerInfo.IsDead || playerInfo.Disconnected),
			_ => false
		};

    public static SingleRoleBase GetLocalPlayerRole()
    {
		if (!TryGetRole(PlayerControl.LocalPlayer.PlayerId, out var role))
		{
			throw new ArgumentNullException("Local Role is Null!!!!!!!!!!");
		}
		return role;
    }

    public static void SetPlayerIdToMultiRoleId(
        byte combType, int roleId, byte playerId, int id, byte bytedRoleType)
    {
        RoleTypes roleType = (RoleTypes)bytedRoleType;

		bool hasVanilaRole = 
			VanillaRoleProvider.IsCrewmateAdditionalRole(roleType) || 
			VanillaRoleProvider.IsImpostorAdditionalRole(roleType);

		var role = CombRole[combType].GetRole(roleId, roleType);

        if (role is null)
		{
			return;
		}

		SingleRoleBase addRole = role.Clone();

		if (addRole is IRoleAbility abilityRole &&
			PlayerControl.LocalPlayer.PlayerId == playerId)
		{
			Helper.Logging.Debug("Try Create Ability NOW!!!");
			abilityRole.CreateAbility();
		}

		addRole.Initialize();
		addRole.SetControlId(id);

		SetNewRole(playerId, addRole);

		if (hasVanilaRole)
		{
			SetNewAnothorRole(playerId, new Solo.VanillaRoleWrapper(roleType));
		}
		Helper.Logging.Debug($"PlayerId:{playerId}   AssignTo:{addRole.RoleName}");
	}
    public static void SetPlyerIdToSingleRoleId(
        int roleId, byte playerId, int controlId)
    {

        if (!Enum.IsDefined(typeof(RoleTypes), Convert.ToUInt16(roleId)))
        {
            if (!NormalRole.TryGetValue(roleId, out var role) ||
				role is null)
            {
				if (
					roleId == (int)ExtremeRoleId.Leader ||
					roleId == (int)ExtremeRoleId.Dove ||
					roleId == (int)ExtremeRoleId.Militant)
				{
					setPlyerIdToSingleRoleFromProvidoer(playerId, roleId, controlId);
					return;
				}
				else
				{
					role = new Xion(playerId);
				}
			}

            setPlyerIdToSingleRole(playerId, role, controlId);
        }
        else
        {
            setPlyerIdToSingleRole(
                playerId,
                new Solo.VanillaRoleWrapper((RoleTypes)roleId),
                controlId);
        }
    }

	public static void RpcReplaceRole(
		byte callerId, byte targetId, ReplaceOperation ops)
	{
		using (var caller = RPCOperator.CreateCaller(
			RPCOperator.Command.ReplaceRole))
		{
			caller.WriteByte(callerId);
			caller.WriteByte(targetId);
			caller.WriteByte((byte)ops);
		}
		RoleReplace(callerId, targetId, ops);
	}

    public static void RoleReplace(
        byte caller, byte targetId, ReplaceOperation ops)
    {
		string prevRoleName = TryGetRole(targetId, out var role) ? role.GetColoredRoleName(true) : "";

        switch(ops)
        {
            case ReplaceOperation.ResetVanillaRole:
                RoleManager.Instance.SetRole(
                    Helper.Player.GetPlayerControlById(targetId),
                    RoleTypes.Crewmate);
                break;
            case ReplaceOperation.ForceReplaceToSidekick:
				JackalRole.TargetToSideKick(caller, targetId);
                break;
            case ReplaceOperation.SidekickToJackal:
                SidekickRole.BecomeToJackal(caller, targetId);
                break;
            case ReplaceOperation.CreateServant:
                QueenRole.TargetToServant(caller, targetId);
                break;
			case ReplaceOperation.TargetToDoll:
				Hypnotist.TargetToDoll(caller, targetId);
				break;
			case ReplaceOperation.ForceReplaceToYardbird:
				Jailer.NotCrewmateToYardbird(caller, targetId);
				break;
			case ReplaceOperation.BecomeLawbreaker:
				if (caller != targetId)
				{
					return;
				}
				Jailer.ToLawbreaker(caller);
				break;
			case ReplaceOperation.ForceRelaceToChimera:
				TuckerRole.TargetToChimera(caller, targetId);
				break;
			case ReplaceOperation.RemoveChimera:
				TuckerRole.RemoveChimera(caller, targetId);
				break;
			case ReplaceOperation.RebornJackal:
				FurryRole.BecomeToJackal(caller, targetId);
				break;
			case ReplaceOperation.ItakoInherit:
				ItakoRole.InheritTargetRole(caller, targetId);
				break;
			case ReplaceOperation.ImitaterInherit:
				Imitater.InheritTargetRole(caller, targetId);
				break;
			case ReplaceOperation.CreateJose:
				FemmeFataleRole.TargetToJose(caller, targetId);
				break;
			case ReplaceOperation.RemoveJose:
				JoseRole.RemoveJose(targetId);
				break;
			default:
                break;
        }

		if (ops is ReplaceOperation.ResetVanillaRole)
		{
			return;
		}
		string callerRoleName = TryGetRole(caller, out var callerRole) ? callerRole.GetColoredRoleName(true) : "";
		string nextRoleName = TryGetRole(targetId, out var nextRole) ? nextRole.GetColoredRoleName(true) : "";

		RoleHistoryContainer.Add(
			targetId, new RoleHistory(
				caller, callerRoleName, prevRoleName, nextRoleName));
	}

    public static void SetNewRole(byte playerId, SingleRoleBase newRole)
    {
        lock (GameRole)
        {
            GameRole[playerId] =  newRole;
            ExtremeRolesPlugin.ShipState.AddGlobalActionRole(newRole);
        }
		EventManager.Instance.Invoke(ModEvent.VisualUpdate);
	}

    public static void SetNewAnothorRole(byte playerId, SingleRoleBase newRole)
    {
		lock (GameRole)
		{
			((MultiAssignRoleBase)GameRole[playerId]).SetAnotherRole(newRole);
			ExtremeRolesPlugin.ShipState.AddGlobalActionRole(newRole);
		}
		EventManager.Instance.Invoke(ModEvent.VisualUpdate);
	}

	private static void setPlyerIdToSingleRoleFromProvidoer(
		byte playerId, int roleId, int controlId)
	{
		if (provider is null)
		{
			provider = ExtremeRolesPlugin.Instance.Provider.GetRequiredService<IRoleProvider>();
		}
		var role = provider.Get((ExtremeRoleId)roleId);

		role.SetControlId(controlId);

		if (!GameRole.ContainsKey(playerId))
		{
			SetNewRole(playerId, role);
		}
		else
		{
			SetNewAnothorRole(playerId, role);

			if (TryGetRole(playerId, out var existRole) &&
				existRole is IRoleAbility multiAssignAbilityRole &&
				PlayerControl.LocalPlayer.PlayerId == playerId &&
				multiAssignAbilityRole.Button != null)
			{
				multiAssignAbilityRole.Button.HotKey = UnityEngine.KeyCode.C;
			}
		}
		Helper.Logging.Debug($"PlayerId:{playerId}   AssignTo:{role.RoleName}");
	}


	private static void setPlyerIdToSingleRole(
        byte playerId, SingleRoleBase role, int controlId)
    {

        SingleRoleBase addRole = role.Clone();

        if (addRole is IRoleAbility abilityRole &&
            PlayerControl.LocalPlayer.PlayerId == playerId)
        {
            Helper.Logging.Debug("Try Create Ability NOW!!!");
            abilityRole.CreateAbility();
        }

        addRole.Initialize();
        addRole.SetControlId(controlId);

        if (!GameRole.ContainsKey(playerId))
        {
            SetNewRole(playerId, addRole);
        }
        else
        {
            SetNewAnothorRole(playerId, addRole);

            if (TryGetRole(playerId, out var existRole) &&
				existRole is IRoleAbility multiAssignAbilityRole &&
                PlayerControl.LocalPlayer.PlayerId == playerId &&
				multiAssignAbilityRole.Button != null)
            {
				multiAssignAbilityRole.Button.HotKey = UnityEngine.KeyCode.C;
			}
        }
        Helper.Logging.Debug($"PlayerId:{playerId}   AssignTo:{addRole.RoleName}");
    }

// TryGet系列：ここでTrueの場合、取得した役職はNullではない！！！！
	public static bool TryGetRole(byte playerId, [NotNullWhen(true)] out SingleRoleBase? role )
		=> GameRole.TryGetValue(playerId, out role) && role is not null;

	public static bool TryGetSafeCastedRole<T>(byte playerId, [NotNullWhen(true)] out T? role) where T : SingleRoleBase
	{
		role = null;
		if (!TryGetRole(playerId, out var checkRole))
		{
			return false;
		}
		role = safeCast<T>(checkRole);
		return role is not null;
	}

	public static bool TryGetSafeCastedLocalRole<T>([NotNullWhen(true)] out T? role) where T : SingleRoleBase
	{
		var rowRole = GetLocalPlayerRole();
		role = safeCast<T>(rowRole);
		return role is not null;
	}

	public static T? GetSafeCastedRole<T>(byte playerId) where T : SingleRoleBase
    {
        TryGetRole(playerId, out var checkRole);
		return safeCast<T>(checkRole);
	}

    public static T? GetSafeCastedLocalPlayerRole<T>() where T : SingleRoleBase
    {
        var checkRole = GetLocalPlayerRole();
        return safeCast<T>(checkRole);
    }

	public static bool GetRoleCastedStatusFlag<T>(SingleRoleBase role, Func<T, bool> statusFlag)
		where T : class
		=> role.Status is not T tStatus || statusFlag.Invoke(tStatus);


	public static bool GetLocalRoleCastedStatusFlag<T>(Func<T, bool> statusFlag)
		where T : class
	{
		var checkRole = GetLocalPlayerRole();
		return
			GetRoleCastedStatusFlag(checkRole, statusFlag) &&
				(
					checkRole is not MultiAssignRoleBase multiAssignRoleBase ||
					multiAssignRoleBase.AnotherRole is null ||
					GetRoleCastedStatusFlag(multiAssignRoleBase.AnotherRole, statusFlag)
				);
	}

    public static (T?, T?) GetInterfaceCastedLocalRole<T>() where T : class
    {
		var checkRole = GetLocalPlayerRole();
		return dualSafeCast<T>(checkRole);
	}

    public static (T?, T?) GetInterfaceCastedRole<T>(byte playerId) where T : class
    {
		TryGetRole(playerId, out var checkRole);
		return dualSafeCast<T>(checkRole);
	}

	public static bool TrySafeCast<T>(SingleRoleBase role, [NotNullWhen(true)] out T? castedRole) where T : SingleRoleBase
	{
		castedRole = safeCast<T>(role);
		return castedRole is not null;
	}


	private static T? safeCast<T>(in SingleRoleBase? checkRole) where T : SingleRoleBase
	{
		if (checkRole is T role)
		{
			return role;
		}

		if (checkRole is MultiAssignRoleBase multiAssignRole &&
			multiAssignRole.AnotherRole is T anotherRole)
		{
			return anotherRole;
		}

		return null;
	}
	private static (T?, T?) dualSafeCast<T>(in SingleRoleBase? checkRole) where T : class
	{
		T? interfacedSingleRole = checkRole as T;
		T? interfacedMultiRole = null;

		if (checkRole is MultiAssignRoleBase multiAssignRole &&
			multiAssignRole.AnotherRole is T anotherRole)
		{
			interfacedMultiRole = anotherRole;
		}

		return (interfacedSingleRole, interfacedMultiRole);
	}

	public static (T?, T?) GetLocalRoleAbility<T>() where T : class
    {
		var checkRole = GetLocalPlayerRole();
		return dualSafeCastAbility<T>(checkRole);
	}

	private static (T?, T?) dualSafeCastAbility<T>(in SingleRoleBase? checkRole) where T : class
	{
		T? interfacedAbility = checkRole?.AbilityClass as T;
		T? interfacedMultiAbility = null;

		if (checkRole is MultiAssignRoleBase multiAssignRole &&
			multiAssignRole?.AnotherRole?.AbilityClass is T anotherRoleAbility)
		{
			interfacedMultiAbility = anotherRoleAbility;
		}

		return (interfacedAbility, interfacedMultiAbility);
	}

	public static (T?, T?) GetRoleStatus<T>(byte playerId) where T : class
	{
		var checkRole = GameRole[playerId];
		return dualSafeCastStatus<T>(checkRole);
	}

	private static (T?, T?) dualSafeCastStatus<T>(in SingleRoleBase? checkRole) where T : class
	{
		T? interfacedAbility = checkRole?.Status as T;
		T? interfacedMultiAbility = null;

		if (checkRole is MultiAssignRoleBase multiAssignRole &&
			multiAssignRole?.AnotherRole?.Status is T anotherRoleAbility)
		{
			interfacedMultiAbility = anotherRoleAbility;
		}

		return (interfacedAbility, interfacedMultiAbility);
	}
}
