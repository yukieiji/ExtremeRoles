using System;
using System.Collections.Generic;

using AmongUs.GameOptions;
using Hazel;
using Moq;
using UnityEngine;
using Xunit;

using ExtremeRoles.Module.CustomOption;
using ExtremeRoles.Roles;
using ExtremeRoles.Roles.Solo.Impostor;

#nullable enable

namespace ExtremeRoles.UnitTest.Roles.Solo.Impostor;

[Collection(nameof(MockSetupHelper.SetupUnityCommonMocks))]
public sealed class OverLoaderTests : IDisposable
{
	private readonly RoleTestContext context;
	private readonly List<byte> rpcCommands = [];
	private readonly List<byte> rpcBytes = [];

	public OverLoaderTests()
	{
		this.context = new RoleTestContext();
		try
		{
			setGameOptions(2, 1);
			Mock<MessageWriter> rpcWriter = new(IntPtr.Zero);
			rpcWriter.Setup(w => w.Write(It.IsAny<byte>())).Callback((byte b) => this.rpcBytes.Add(b));
			this.context.ClientMock
				.Setup(c => c.StartRpcImmediately(It.IsAny<uint>(), It.IsAny<byte>(), It.IsAny<SendOption>(), It.IsAny<int>()))
				.Callback((uint _, byte cmd, SendOption _, int _) => this.rpcCommands.Add(cmd))
				.Returns(rpcWriter.Object);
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
	public void CreateRoleAllOption_CreatesExpectedDefaultOptions()
	{
		// Arrange
		int groupId = ExtremeRoleManager.GetRoleGroupId(ExtremeRoleId.OverLoader);
		OverLoader role = new();

		// Act
		role.CreateRoleAllOption();

		// Assert
		bool exists = OptionManager.Instance.TryGetCategory(OptionTab.ImpostorTab, groupId, out var category);
		Assert.True(exists);
		Assert.NotNull(category);
		Assert.Equal(0, role.Loader.GetValue<OverLoader.OverLoaderOption, int>(OverLoader.OverLoaderOption.AwakeKillCount));
		Assert.Equal(75.0f, role.Loader.GetValue<OverLoader.OverLoaderOption, float>(OverLoader.OverLoaderOption.KillCoolReduceRate), 1);
		Assert.Equal(1.5f, role.Loader.GetValue<OverLoader.OverLoaderOption, float>(OverLoader.OverLoaderOption.MoveSpeed), 1);
	}

	[Fact]
	public void SwitchAbility_WhenActivateTrue_SetsIsOverLoadTrue()
	{
		// Arrange
		OverLoader role = createInitialized(0, 0);
		ExtremeRoleManager.GameRole[1] = role;

		// Act
		OverLoader.SwitchAbility(1, true);

		// Assert
		Assert.True(role.IsOverLoad);
	}

	[Fact]
	public void SwitchAbility_WhenActivateFalse_SetsIsOverLoadFalse()
	{
		// Arrange
		OverLoader role = createInitialized(0, 0);
		ExtremeRoleManager.GameRole[1] = role;
		OverLoader.SwitchAbility(1, true);

		// Act
		OverLoader.SwitchAbility(1, false);

		// Assert
		Assert.False(role.IsOverLoad);
	}

	[Fact]
	public void SwitchAbility_WhenPlayerMissing_LeavesExistingRoleUnchanged()
	{
		// Arrange
		OverLoader role = createInitialized(0, 0);
		ExtremeRoleManager.GameRole[1] = role;

		// Act
		OverLoader.SwitchAbility(99, true);

		// Assert
		Assert.False(role.IsOverLoad);
	}

	[Fact]
	public void UseAbility_AppliesKillCoolReductionRangeAndSendsOnRpc()
	{
		// Arrange
		OverLoader role = createInitialized(2, 0);
		ExtremeRoleManager.GameRole[1] = role;
		float defaultCool = role.KillCoolTime;
		this.rpcCommands.Clear();
		this.rpcBytes.Clear();
		this.context.ResetRpcBuffers();

		// Act
		bool used = role.UseAbility();

		// Assert
		Assert.True(used);
		Assert.Equal(defaultCool * 0.25f, role.KillCoolTime, 2);
		Assert.Equal(2, role.KillRange);
		Assert.True(role.IsOverLoad);
		Assert.Equal([(byte)RPCOperator.Command.OverLoaderSwitchAbility], this.rpcCommands);
		Assert.Equal([(byte)1, byte.MaxValue], this.rpcBytes);
	}

	[Fact]
	public void CleanUp_RestoresDefaultKillCoolRangeAndSendsOffRpc()
	{
		// Arrange
		OverLoader role = createInitialized(2, 0);
		ExtremeRoleManager.GameRole[1] = role;
		float defaultCool = role.KillCoolTime;
		int defaultRange = role.KillRange;
		role.UseAbility();
		this.rpcCommands.Clear();
		this.rpcBytes.Clear();
		this.context.ResetRpcBuffers();

		// Act
		role.CleanUp();

		// Assert
		Assert.Equal(defaultCool, role.KillCoolTime, 2);
		Assert.Equal(defaultRange, role.KillRange);
		Assert.False(role.IsOverLoad);
		Assert.Equal([(byte)RPCOperator.Command.OverLoaderSwitchAbility], this.rpcCommands);
		Assert.Equal([(byte)1, byte.MinValue], this.rpcBytes);
	}

	[Fact]
	public void CreateAbility_InitializesButton()
	{
		// Arrange
		OverLoader role = createInitialized(2, 0);
		this.context.AddCachedSprite(ExtremeRoles.Resources.ObjectPath.OverLoaderOverLoad);
		this.context.AddCachedSprite(ExtremeRoles.Resources.ObjectPath.OverLoaderDownLoad);

		// Act
		role.CreateAbility();

		// Assert
		Assert.NotNull(role.Button);
	}

	[Fact]
	public void GetDisplayInfo_WhenAwake_ReturnsOverLoaderInfo()
	{
		// Arrange
		OverLoader role = createInitialized(2, 0);
		this.context.SetLobbyMode(true);

		// Act
		string name = role.GetColoredRoleName(false);
		string desc = role.GetFullDescription();

		// Assert
		Assert.Contains("OverLoader", name);
		Assert.Equal("OverLoaderFullDescription", desc);
	}

	[Fact]
	public void GetDisplayInfo_WhenAsleep_ReturnsImpostorDisguise()
	{
		// Arrange
		OverLoader role = createInitialized(1, 1);
		this.context.SetLobbyMode(false);
		MockGameOptionsManagerget_InstanceHelper? previous = MockGameOptionsManagerget_InstanceHelper.Instance;
		MockExtensionsToTextColorHelper? prevTextColor = MockExtensionsToTextColorHelper.Instance;
		Mock<MockExtensionsToTextColorHelper> textColor = new();
		textColor.Setup(h => h.Invoke(It.IsAny<Color>())).Returns("<color=#FF0000>");
		MockExtensionsToTextColorHelper.Instance = textColor.Object;
		try
		{
			// Act
			string name = role.GetColoredRoleName(false);
			string desc = role.GetFullDescription();
			string important = role.GetImportantText();
			string intro = role.GetIntroDescription();
			Color color = role.GetNameColor(false);
			string fakeOpt = role.GetFakeOptionString();
			bool canUse = role.IsAbilityUse();

			// Assert
			Assert.Contains("Impostor", name);
			Assert.Equal("ImpostorFullDescription", desc);
			Assert.NotEmpty(important);
			Assert.NotEmpty(intro);
			Assert.Equal(Palette.ImpostorRed, color);
			Assert.Equal(string.Empty, fakeOpt);
			Assert.False(canUse);
		}
		finally
		{
			MockExtensionsToTextColorHelper.Instance = prevTextColor!;
			MockGameOptionsManagerget_InstanceHelper.Instance = previous!;
		}
	}

	[Fact]
	public void Update_AfterKillMeetsAwakeKillCount_AwakesRoleAndEnablesAbilityUse()
	{
		// Arrange
		this.context.SetLobbyMode(false);
		OverLoader role = createInitialized(1, 1);
		this.context.AddCachedSprite(ExtremeRoles.Resources.ObjectPath.OverLoaderOverLoad);
		this.context.AddCachedSprite(ExtremeRoles.Resources.ObjectPath.OverLoaderDownLoad);
		role.CreateAbility();
		ExtremeRoleManager.GameRole[1] = role;
		this.context.SetupGameData(this.context.LocalPlayerInfoMock.Object);
		var (victim, _) = RoleTestContext.CreatePlayerMock(2, "Victim", Vector3.zero, false, false);
		role.TryRolePlayerKillTo(this.context.LocalPlayerMock.Object, victim.Object);

		// Act
		role.Update(this.context.LocalPlayerMock.Object);

		// Assert
		Assert.True(role.IsAwake);
		Assert.True(role.IsAbilityUse());
	}

	[Fact]
	public void Update_BeforeKillMeetsAwakeKillCount_StaysAsleepAndHidesButton()
	{
		// Arrange
		this.context.SetLobbyMode(false);
		OverLoader role = createInitialized(1, 1);
		this.context.AddCachedSprite(ExtremeRoles.Resources.ObjectPath.OverLoaderOverLoad);
		this.context.AddCachedSprite(ExtremeRoles.Resources.ObjectPath.OverLoaderDownLoad);
		role.CreateAbility();
		ExtremeRoleManager.GameRole[1] = role;
		this.context.SetupGameData(this.context.LocalPlayerInfoMock.Object);
		this.context.ClearButtonSetActiveCalls();

		// Act
		role.Update(this.context.LocalPlayerMock.Object);

		// Assert
		Assert.False(role.IsAwake);
		Assert.False(role.IsAbilityUse());
		Assert.Contains(false, this.context.ButtonSetActiveCalls);
	}

	private OverLoader createInitialized(int awakeImpNum, int awakeKillCount)
	{
		OverLoader role = new();
		role.CreateRoleAllOption();
		if (awakeImpNum > 0)
		{
			this.context.SetOptionSelection(role.Loader, OverLoader.OverLoaderOption.AwakeImpostorNum, awakeImpNum - 1);
		}
		this.context.SetOptionSelection(role.Loader, OverLoader.OverLoaderOption.AwakeKillCount, awakeKillCount);
		role.Initialize();
		return role;
	}

	private static void setGameOptions(int numImpostors, int killDistance)
	{
		Mock<IGameOptions> optsMock = new(IntPtr.Zero);
		optsMock.Setup(o => o.GetInt(Int32OptionNames.NumImpostors)).Returns(numImpostors);
		optsMock.Setup(o => o.GetInt(Int32OptionNames.KillDistance)).Returns(killDistance);
		Mock<GameOptionsManager> mgrMock = new(IntPtr.Zero);
		mgrMock.SetupGet(m => m.CurrentGameOptions).Returns(optsMock.Object);
		Mock<MockGameOptionsManagerget_InstanceHelper> helper = new();
		helper.Setup(h => h.Invoke()).Returns(mgrMock.Object);
		MockGameOptionsManagerget_InstanceHelper.Instance = helper.Object;
	}
}
