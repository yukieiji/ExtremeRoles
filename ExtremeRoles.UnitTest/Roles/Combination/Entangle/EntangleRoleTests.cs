using System;

using Moq;
using UnityEngine;
using Xunit;

using ExtremeRoles.GameMode.RoleSelector;
using ExtremeRoles.Helper;
using ExtremeRoles.Module.Ability;
using ExtremeRoles.Module.SystemType;
using ExtremeRoles.Module.SystemType.Roles;
using ExtremeRoles.Performance;
using ExtremeRoles.Resources;
using ExtremeRoles.Roles;
using ExtremeRoles.Roles.API;
using ExtremeRoles.Roles.API.Interface;
using ExtremeRoles.Roles.Combination;
using ExtremeRoles.Roles.Combination.Entangle;
using ExtremeRoles.Roles.Solo.Crewmate;

#nullable enable

namespace ExtremeRoles.UnitTest.Roles.Combination.Entangle;

[Collection(nameof(MockSetupHelper.SetupUnityCommonMocks))]
public sealed class EntangleRoleTests : IDisposable
{
	private readonly RoleTestContext context;

	public EntangleRoleTests()
	{
		this.context = new RoleTestContext();
		try
		{
			this.context.AddCachedSprite(ObjectPath.TestButton);
			this.context.SetProgressState(GameProgressSystem.Progress.Task);
		}
		catch
		{
			Dispose();
			throw;
		}
	}

	public void Dispose()
	{
		this.context.Dispose();
	}

	[Fact]
	public void EntangleManager_RegistersCrewmateOnlyCombinationWithMinimumTwo()
	{
		// Arrange
		EntangleManager manager = new EntangleManager();

		// Act
		manager.CreateRoleAllOption();
		ExtremeRoleId roleId = manager.BaseRole.Core.Id;
		int defaultCount = manager.Loader.GetValue<RoleAbilityCommonOption, int>(RoleAbilityCommonOption.AbilityCount);
		float defaultCool = manager.Loader.GetValue<RoleAbilityCommonOption, float>(RoleAbilityCommonOption.AbilityCoolTime);
		bool hasImpostorOption = manager.Loader.TryGetValue(CombinationRoleCommonOption.IsAssignImposter, out bool _);

		// Assert
		Assert.Equal(ExtremeRoleId.Entangle, roleId);
		Assert.Equal(3, defaultCount);
		Assert.Equal(30.0f, defaultCool);
		Assert.False(hasImpostorOption);
	}

	[Fact]
	public void Registration_IncludesEntangleInCombRoleAndClassicOnly()
	{
		// Arrange
		ClassicGameModeRoleSelector classicSelector = new ClassicGameModeRoleSelector();
		HideNSeekGameModeRoleSelector hideNSeekSelector = new HideNSeekGameModeRoleSelector();

		// Act
		bool inCombRole = ExtremeRoleManager.CombRole.ContainsKey((byte)CombinationRoleType.Entangle);
		bool inClassic = false;
		foreach (CombinationRoleType combType in classicSelector.UseCombRoleType)
		{
			if (combType == CombinationRoleType.Entangle)
			{
				inClassic = true;
				break;
			}
		}

		bool inHideNSeek = false;
		foreach (CombinationRoleType combType in hideNSeekSelector.UseCombRoleType)
		{
			if (combType == CombinationRoleType.Entangle)
			{
				inHideNSeek = true;
				break;
			}
		}

		// Assert
		Assert.True(inCombRole);
		Assert.True(inClassic);
		Assert.False(inHideNSeek);
	}

	[Fact]
	public void CreateAbility_BeforeInitializeAndSetControlId_BindsSharedStateProperly()
	{
		// Arrange
		EntangleManager manager = new EntangleManager();
		manager.CreateRoleAllOption();
		EntangleRole role = (EntangleRole)manager.BaseRole.Clone();
		this.context.SetOptionSelection(manager.Loader, RoleAbilityCommonOption.AbilityCount, 3);
		this.context.SetOptionSelection(manager.Loader, RoleAbilityCommonOption.AbilityCoolTime, 19);

		Mock<CustomNetworkTransform> selfNet = new(IntPtr.Zero);
		this.context.LocalPlayerMock.SetupGet(p => p.NetTransform).Returns(selfNet.Object);
		var (partner, _) = RoleTestContext.CreatePlayerMock(2, "Partner", new Vector3(4f, 5f, 0f), false, false);
		Mock<CustomNetworkTransform> partnerNet = new(IntPtr.Zero);
		partner.SetupGet(p => p.NetTransform).Returns(partnerNet.Object);
		PlayerCache.AddPlayerControl(partner.Object);
		EntangleRole partnerRole = (EntangleRole)manager.BaseRole.Clone();
		partnerRole.Initialize();
		partnerRole.SetControlId(77);
		ExtremeRoleManager.GameRole[1] = role;
		ExtremeRoleManager.GameRole[2] = partnerRole;

		// Act (matches ExtremeRoleManager.setPlyerIdToSingleRole order)
		role.CreateAbility();
		role.Initialize();
		role.SetControlId(77);

		// Assert
		Assert.NotNull(role.Button);
		Assert.IsType<EntangleAbilityBehavior>(role.Button.Behavior);
		Assert.True(role.IsAbilityUse());
		Assert.True(ExtremeSystemTypeManager.Instance.ExistSystem(EntangleSystem.Type));
	}

	[Fact]
	public void Update_DuringTaskPhase_RefreshesPartnerStatusAndSyncsButtonCooldownTimer()
	{
		// Arrange
		EntangleRole role = EntangleTestHelper.CreateInitializedRole(this.context, 15, 3, 20.0f);
		role.CreateAbility();
		var (partner, _) = RoleTestContext.CreatePlayerMock(2, "Partner", new Vector3(5f, 5f, 0f), false, false);
		EntangleRole partnerRole = EntangleTestHelper.CreateInitializedRole(this.context, 15, 3, 20.0f);
		ExtremeRoleManager.GameRole[1] = role;
		ExtremeRoleManager.GameRole[2] = partnerRole;
		PlayerCache.AddPlayerControl(partner.Object);
		EntangleSystem system = EntangleSystem.Get();
		EntangleSystem.GroupState group = system.EnsureGroup(15, 3, 20.0f);
		group.Tick(8.0f);

		// Act
		role.Update(this.context.LocalPlayerMock.Object);

		// Assert
		EntangleStatusModel? status = role.Status as EntangleStatusModel;
		Assert.NotNull(status);
		Assert.True(status.HasAlivePartner);
		Assert.True(status.HasSwappablePartner);
		Assert.NotNull(role.Button);
		Assert.Equal(12.0f, role.Button.Timer);
	}

	[Fact]
	public void Update_OutsideTaskPhase_SkipsPartnerRefreshAndTimerSync()
	{
		// Arrange
		EntangleRole role = EntangleTestHelper.CreateInitializedRole(this.context, 15, 3, 20.0f);
		role.CreateAbility();
		var (partner, _) = RoleTestContext.CreatePlayerMock(2, "Partner", new Vector3(5f, 5f, 0f), false, false);
		ExtremeRoleManager.GameRole[1] = role;
		ExtremeRoleManager.GameRole[2] = EntangleTestHelper.CreateInitializedRole(this.context, 15, 3, 20.0f);
		PlayerCache.AddPlayerControl(partner.Object);
		this.context.SetProgressState(GameProgressSystem.Progress.Meeting);

		// Act
		role.Update(this.context.LocalPlayerMock.Object);

		// Assert
		EntangleStatusModel? status = role.Status as EntangleStatusModel;
		Assert.NotNull(status);
		Assert.False(status.HasAlivePartner);
		Assert.False(status.HasSwappablePartner);
	}

	[Fact]
	public void ChargerIntegration_PropagatesAddedCountAndShortenedCooldownToGroup()
	{
		// Arrange
		this.context.AddCachedAudio(Sound.Type.ChargerCharge);
		EntangleRole role = EntangleTestHelper.CreateInitializedRole(this.context, 21, 3, 20.0f);
		ExtremeRoleManager.GameRole[1] = role;
		role.CreateAbility();
		EntangleSystem system = EntangleSystem.Get();
		EntangleSystem.GroupState group = system.EnsureGroup(21, 3, 20.0f);
		role.Update(this.context.LocalPlayerMock.Object);

		// Act
		Charger.ApplyChargeEffect(2, false);
		role.Update(this.context.LocalPlayerMock.Object);

		// Assert
		Assert.Equal(5, group.RemainingCount);
		Assert.Equal(0.1f, group.CoolDownTimer);
	}

	[Fact]
	public void MultiAssign_DoesNotExposeEntanglePartnerColorOrNameTag()
	{
		// Arrange
		EntangleRole selfRole = EntangleTestHelper.CreateInitializedRole(this.context, 9, 3, 20.0f);
		selfRole.CanHasAnotherRole = true;
		selfRole.SetAnotherRole(new SpecialCrew());
		EntangleRole partnerRole = EntangleTestHelper.CreateInitializedRole(this.context, 9, 3, 20.0f);

		// Act
		Color seeColor = selfRole.GetTargetRoleSeeColor(partnerRole, 2);
		string nameTag = selfRole.GetRolePlayerNameTag(partnerRole, 2);

		// Assert
		Assert.Equal(Palette.White, seeColor);
		Assert.Equal(string.Empty, nameTag);
	}

	[Fact]
	public void IsAbilityUse_BeforeInitialize_ReturnsFalse()
	{
		// Arrange
		EntangleRole role = new EntangleRole();

		// Act
		bool isUse = role.IsAbilityUse();

		// Assert
		Assert.False(isUse);
	}

	[Fact]
	public void UseAbility_BeforeInitialize_ReturnsFalse()
	{
		// Arrange
		EntangleRole role = new EntangleRole();

		// Act
		bool used = role.UseAbility();

		// Assert
		Assert.False(used);
	}
}
