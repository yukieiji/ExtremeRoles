using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Text;

using ExtremeRoles.GameMode;
using ExtremeRoles.Module.Interface;
using ExtremeRoles.Module.SpecialWinChecker;
using ExtremeRoles.Performance.Il2Cpp;
using ExtremeRoles.Roles;
using ExtremeRoles.Roles.API;
using ExtremeRoles.Roles.API.Extension.State;
using ExtremeRoles.Roles.API.Interface.Status;
using ExtremeRoles.Roles.Combination.Avalon;
using ExtremeRoles.Roles.Combination.HeroAcademia;
using ExtremeRoles.Roles.Solo.Liberal;
using ExtremeRoles.Roles.Solo.Neutral;
using ExtremeRoles.Roles.Solo.Neutral.Madmate;

#nullable enable

namespace ExtremeRoles.Module.GameEnd;

public sealed class NeutralSeparateTeamContainer()
{
	public readonly record struct NeutralTeam(NeutralSeparateTeam Team, int Id);
	public readonly record struct NeutralSubTeam(NeutralTeam Main, NeutralSeparateTeam Sub);

	public IReadOnlyDictionary<NeutralTeam, int> Team
	{
		get
		{
			foreach (var (sub, num) in this.subTeam)
			{
				if (this.neutralTeam.ContainsKey(sub.Main))
				{
					continue;
				}
				this.neutralTeam[new NeutralTeam(sub.Sub, sub.Main.Id)] = num;
			}
			return this.neutralTeam;
		}
	}
	private readonly Dictionary<NeutralTeam, int> neutralTeam = [];
	private readonly Dictionary<NeutralSubTeam, int> subTeam = [];

	public void Clear()
	{
		this.neutralTeam.Clear();
		this.subTeam.Clear();
	}

	public void Add(NeutralSeparateTeam team, int id)
	{
		var key = new NeutralTeam(team, id);
		if (this.neutralTeam.TryGetValue(key, out int num))
		{
			this.neutralTeam[key] = num + 1;
		}
		else
		{
			this.neutralTeam.Add(key, 1);
		}
	}
	public void AddSubTeam(NeutralSeparateTeam main, NeutralSeparateTeam sub, int id)
	{
		var key = new NeutralSubTeam(new(main, id), sub);
		if (this.subTeam.TryGetValue(key, out int num))
		{
			this.subTeam[key] = num + 1;
		}
		else
		{
			this.subTeam.Add(key, 1);
		}
	}
}

public sealed class NeutralSeparateTeamBuilder()
{
	public IReadOnlyDictionary<NeutralSeparateTeamContainer.NeutralTeam, int> Team => neutralTeam.Team;
	private readonly NeutralSeparateTeamContainer neutralTeam = new NeutralSeparateTeamContainer();
	private int cacheId = 0;

	public void Clear()
	{
		this.cacheId = 0;
		this.neutralTeam.Clear();
	}

	public void Add(
		in SingleRoleBase role,
		in ExtremeRoleId roleId,
		in int gameControlId)
	{
		this.cacheId = gameControlId;

		var team = roleId switch
		{
			ExtremeRoleId.Alice => NeutralSeparateTeam.Alice,
			ExtremeRoleId.Jackal or ExtremeRoleId.Sidekick => NeutralSeparateTeam.Jackal,
			ExtremeRoleId.Lover => NeutralSeparateTeam.Lover,
			ExtremeRoleId.Missionary => NeutralSeparateTeam.Missionary,
			ExtremeRoleId.Yandere => NeutralSeparateTeam.Yandere,
			ExtremeRoleId.Miner => NeutralSeparateTeam.Miner,
			ExtremeRoleId.Eater => NeutralSeparateTeam.Eater,
			ExtremeRoleId.Traitor => NeutralSeparateTeam.Traitor,
			ExtremeRoleId.Queen or ExtremeRoleId.Servant => NeutralSeparateTeam.Queen,
			ExtremeRoleId.Delinquent => NeutralSeparateTeam.Kids,
			ExtremeRoleId.Tucker or ExtremeRoleId.Chimera => NeutralSeparateTeam.Tucker,
			ExtremeRoleId.Punisher => NeutralSeparateTeam.Punisher,
			ExtremeRoleId.FemmeFatale => NeutralSeparateTeam.FemmeFatale,
			_ => NeutralSeparateTeam.None,
		};

		if (team is not NeutralSeparateTeam.None)
		{
			addNeutralTeams(team);
			return;
		}

		// 基本的にはキル持ちの特定の役職のときに実行
		// メインチームが生存 => メインチームの人数にカウントしない、サブチームのカウントも行わない(行ってもいいが消す)
		// メインチームがいない => サブチームのカウントを行う、サブチームが勝てばメインチームの勝利判定
		if (role.CanKill &&
			role.Status is ISubTeam subTeam &&
			subTeam.IsSub)
		{
			this.neutralTeam.AddSubTeam(subTeam.Main, subTeam.Sub, this.cacheId);
		}

		switch (roleId)
		{
			case ExtremeRoleId.Vigilante:
				if (((Vigilante)role).Condition ==
					Vigilante.VigilanteCondition.NewEnemyNeutralForTheShip)
				{
					addNeutralTeams(NeutralSeparateTeam.Vigilante);
				}
				break;
			case ExtremeRoleId.Monika:
				if (((Monika)role).IsSoloTeam)
				{
					addNeutralTeams(NeutralSeparateTeam.Monika);
				}
				break;
			default:
				checkMultiAssignedServant(role);
				break;
		}
	}

	private void checkMultiAssignedServant(SingleRoleBase role)
	{
		if (role is MultiAssignRoleBase multiAssignRole &&
			multiAssignRole.AnotherRole?.Core.Id == ExtremeRoleId.Servant)
		{
			addNeutralTeams(NeutralSeparateTeam.Queen);
		}
	}

	private void addNeutralTeams(NeutralSeparateTeam team)
	{
		this.neutralTeam.Add(team, this.cacheId);
	}
}

public sealed class PlayerStatistics() : IPlayerStatistics
{
	public int AllTeamCrewmate { get; private set; }

	public int TeamImpostorAlive { get; private set; }
	public int TeamCrewmateAlive { get; private set; }

	public int TeamNeutralAlive { get; private set; }

	public int TeamLiberalAlive { get; private set; }
	public int LiberalMilitantAlive { get; private set; }
	public bool LeaderIsBlockKill { get; private set; }

	public int TotalAlive { get; private set; }
	public int AssassinAlive { get; private set; }

	public IReadOnlyDictionary<int, IWinChecker> SpecialWinCheckRoleAlive => this.specialWinCheckRoleAlive;
	public IReadOnlyDictionary<NeutralSeparateTeamContainer.NeutralTeam, int> SeparatedNeutralAlive => this.builder.Team;

	public const int SameNeutralGameControlId = int.MaxValue;
	private readonly NeutralSeparateTeamBuilder builder = new NeutralSeparateTeamBuilder();
	private readonly Dictionary<int, IWinChecker> specialWinCheckRoleAlive = [];

	public override string ToString()
	{
		var builder = new StringBuilder();

		builder.AppendLine("------------ Current Player Statistics ------------");
		builder.AppendLine($"Total Player Alive : {this.TotalAlive}");
		builder.AppendLine($"Crewmate Alive : {this.TeamCrewmateAlive} / {this.AllTeamCrewmate}");
		builder.AppendLine($"Impostor Alive :{this.TeamImpostorAlive}");
		builder.AppendLine($"Assassin Alive : {this.AssassinAlive}");
		builder.AppendLine($"Neutral Alive : {this.TeamNeutralAlive}");
		builder.AppendLine($"Liberal Alive : {this.TeamLiberalAlive}");

		builder.AppendLine("------ Neutral Win Special Checker ------");
		foreach (var (id, winChecker) in this.SpecialWinCheckRoleAlive)
		{
			builder.AppendLine(
				$"{winChecker} --- GameControlId:{id} --- IsWin:{winChecker.IsWin(this)}");
		}

		builder.AppendLine(
			$"------ Neutral Separate Teams --- CurrentAliveTeams:{this.SeparatedNeutralAlive.Count} ------");
		foreach (var ((team, id), aliveNum) in this.SeparatedNeutralAlive)
		{
			builder.AppendLine(
				$"{team} --- GameControlId:{id} --- AliveNum: {aliveNum}");
		}
		return builder.ToString();
	}

	public void Update()
	{
		reset();

		foreach (NetworkedPlayerInfo playerInfo in
			GameData.Instance.AllPlayers.GetFastEnumerator())
		{
			if (!tryGetActivePlayerRole(playerInfo, out SingleRoleBase? role))
			{
				continue;
			}

			updatePlayer(playerInfo, role);
		}
	}

	private void reset()
	{
		this.TotalAlive = 0;

		this.AllTeamCrewmate = 0;
		this.TeamCrewmateAlive = 0;

		this.TeamNeutralAlive = 0;

		this.TeamImpostorAlive = 0;

		this.TeamLiberalAlive = 0;
		this.LiberalMilitantAlive = 0;
		this.LeaderIsBlockKill = false;

		this.AssassinAlive = 0;

		this.builder.Clear();
		this.specialWinCheckRoleAlive.Clear();
	}

	private static bool tryGetActivePlayerRole(
		NetworkedPlayerInfo? playerInfo,
		[NotNullWhen(true)] out SingleRoleBase? role)
	{
		role = null;
		return playerInfo != null &&
			!playerInfo.Disconnected &&
			ExtremeRoleManager.TryGetRole(playerInfo.PlayerId, out role);
	}

	private void updatePlayer(
		NetworkedPlayerInfo playerInfo,
		SingleRoleBase role)
	{
		// クルーのカウントを数える
		if (role.IsCrewmate())
		{
			++this.AllTeamCrewmate;
		}

		// 死んでたら、または生存カウントしないマッドメイトなら次のプレイヤーへ
		if (!isCountableAlivePlayer(playerInfo, role))
		{
			return;
		}

		++this.TotalAlive;
		ExtremeRoleId roleId = role.Core.Id;

		if (ExtremeRoleManager.SpecialWinCheckRole.Contains(roleId))
		{
			addSpecialWinCheckRole(
				in this.specialWinCheckRoleAlive,
				role.GameControlId,
				roleId,
				role,
				playerInfo.PlayerId);
		}

		updateAliveTeam(role);
	}

	private static bool isCountableAlivePlayer(
		NetworkedPlayerInfo playerInfo,
		SingleRoleBase role)
		=> !(
			playerInfo.IsDead || isUncountedMadmate(role)
		);

	private static bool isUncountedMadmate(SingleRoleBase role)
		=> role.Core.Id is ExtremeRoleId.Madmate &&
			role is MadmateRole madmate &&
			madmate.IsDontCountAliveCrew;

	private void updateAliveTeam(SingleRoleBase role)
	{
		switch (role.Core.Team)
		{
			case ExtremeRoleType.Crewmate:
				++this.TeamCrewmateAlive;
				break;
			case ExtremeRoleType.Impostor:
				updateImpostorAlive(role);
				break;
			case ExtremeRoleType.Neutral:
				updateNeutralAlive(role);
				break;
			case ExtremeRoleType.Liberal:
				updateLiberalAlive(role);
				break;
			default:
				break;
		}
	}

	private void updateImpostorAlive(SingleRoleBase role)
	{
		if (isBlockedAssassin(role))
		{
			++this.AssassinAlive;
		}
		++this.TeamImpostorAlive;
	}

	private static bool isBlockedAssassin(SingleRoleBase role)
		=> role.Core.Id == ExtremeRoleId.Assassin &&
			role is Assassin { Status: AssassinStatusModel status } &&
			(status.IsBlockKill || status.IsBlockKillFromNeutral);

	private void updateNeutralAlive(SingleRoleBase role)
	{
		int gameControlId = role.GameControlId;
		if (ExtremeGameModeManager.Instance.ShipOption.IsSameNeutralSameWin)
		{
			gameControlId = SameNeutralGameControlId;
		}

		++this.TeamNeutralAlive;
		this.builder.Add(role, role.Core.Id, gameControlId);
	}

	private void updateLiberalAlive(SingleRoleBase role)
	{
		++this.TeamLiberalAlive;

		bool isThisRoleLeaderAndBlockKill = false;
		// リーダーは一人だけなのでここが更新されるのは生存中かつこのメソッドが呼ばれて一回のみ
		// なので生存していない場合falseになるんですねぇ
		if (role.AbilityClass is LeaderAbilityHandler leaderAbility)
		{
			this.LeaderIsBlockKill = leaderAbility.IsBlockKill;
			isThisRoleLeaderAndBlockKill = this.LeaderIsBlockKill;
		}

		// ミリタントを数えるが、リーダーがミリタントのときは無敵設定されてるとカウントしないように
		if (role.CanKill() && !isThisRoleLeaderAndBlockKill)
		{
			++this.LiberalMilitantAlive;
		}
	}

	private static void addSpecialWinCheckRole(
		in Dictionary<int, IWinChecker> roleData,
		int gameControlId,
		ExtremeRoleId roleId,
		SingleRoleBase role,
		byte playerId)
	{

		if (roleData.TryGetValue(gameControlId, out var winChecker))
		{
			winChecker.AddAliveRole(playerId, role);
		}
		else
		{
			winChecker = roleId switch
			{
				ExtremeRoleId.Lover => new LoverWinChecker(),
				ExtremeRoleId.Vigilante => new VigilanteWinChecker(),
				ExtremeRoleId.Delinquent => new KidsWinChecker(),
				ExtremeRoleId.Yandere => new YandereWinChecker(),
				ExtremeRoleId.Hatter => new HatterWinChecker(),
				ExtremeRoleId.Monika => new MonikaAliveWinChecker(),
				ExtremeRoleId.Mastermind => new MastermindWinChecker(),
				_ => null,
			};
			if (winChecker is not null)
			{
				winChecker.AddAliveRole(playerId, role);
				roleData.Add(gameControlId, winChecker);
			}
		}
	}
}
