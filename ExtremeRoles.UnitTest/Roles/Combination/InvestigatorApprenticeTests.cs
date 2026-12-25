using System;

using Moq;
using UnityEngine;
using Xunit;

using ExtremeRoles.Module.CustomOption;
using ExtremeRoles.Roles;
using ExtremeRoles.Roles.Combination.InvestigatorOffice;

#nullable enable

namespace ExtremeRoles.UnitTest.Roles.Combination;

[Collection(nameof(MockSetupHelper.SetupUnityCommonMocks))]
public sealed class InvestigatorApprenticeTests : IDisposable
{
	private readonly RoleTestContext context;
	private readonly MockMinigameget_InstanceHelper? previousMinigameHelper;

	public InvestigatorApprenticeTests()
	{
		this.previousMinigameHelper = MockMinigameget_InstanceHelper.Instance;
		this.context = new RoleTestContext();
		this.context.AddCachedAssetBundle(
			string.Format(ExtremeRoles.Resources.ObjectPath.AssetPlace, ExtremeRoles.Resources.ObjectPath.Meeting.ToLower()),
			new Mock<Sprite>(IntPtr.Zero).Object);
		setMinigame(null);
	}

	public void Dispose()
	{
		MockMinigameget_InstanceHelper.Instance = this.previousMinigameHelper!;
		this.context.Dispose();
	}

	[Fact]
	public void Constructor_WithOtherVision_AppliesConfiguredVision()
	{
		// Arrange
		InvestigatorOfficeManager manager = new();
		manager.CreateRoleAllOption();
		InvestigatorApprentice.InvestigatorApprenticeOptionHolder option = new()
		{
			HasOtherVision = true,
			Vision = 3.5f,
			ApplyEnvironmentVisionEffect = true,
			HasOtherButton = true,
			HasOtherButtonNum = 2,
		};

		// Act
		InvestigatorApprentice role = new(manager.Loader, 1, option);

		// Assert
		Assert.Equal(ExtremeRoleId.InvestigatorApprentice, role.Core.Id);
		Assert.True(role.HasOtherVision);
		Assert.Equal(3.5f, role.Vision, 3);
		Assert.True(role.IsApplyEnvironmentVision);
		Assert.Equal(1, role.GameControlId);
	}

	[Fact]
	public void IsOpen_ReflectsMinigameInstanceState()
	{
		// Arrange
		InvestigatorOfficeManager manager = new();
		manager.CreateRoleAllOption();
		OptionManager.Instance.TryGetCategory(
			OptionTab.CombinationTab,
			ExtremeRoleManager.GetCombRoleGroupId(CombinationRoleType.InvestigatorOffice),
			out var cate);
		var loader = new ExtremeRoles.Module.CustomOption.OptionLoadWrapper(cate!, 2 * ExtremeRoleManager.OptionOffsetPerRole);
		InvestigatorApprentice role = new(loader, 1, default);

		// Act
		bool openWhenNull = role.IsOpen();
		Mock<Minigame> minigame = new(IntPtr.Zero);
		setMinigame(minigame.Object);
		bool openWhenPresent = role.IsOpen();

		// Assert
		Assert.False(openWhenNull);
		Assert.True(openWhenPresent);
	}

	[Fact]
	public void CleanUp_WhenMeetingMinigameSet_ClosesMinigame()
	{
		// Arrange
		InvestigatorOfficeManager manager = new();
		manager.CreateRoleAllOption();
		OptionManager.Instance.TryGetCategory(
			OptionTab.CombinationTab,
			ExtremeRoleManager.GetCombRoleGroupId(CombinationRoleType.InvestigatorOffice),
			out var cate);
		var loader = new ExtremeRoles.Module.CustomOption.OptionLoadWrapper(cate!, 2 * ExtremeRoleManager.OptionOffsetPerRole);
		InvestigatorApprentice role = new(loader, 1, default);
		Mock<Minigame> minigame = new(IntPtr.Zero);
		typeof(InvestigatorApprentice)
			.GetField("meeting", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!
			.SetValue(role, minigame.Object);

		// Act
		role.CleanUp();

		// Assert
		minigame.Verify(m => m.Close(), Times.Once);
	}

	[Fact]
	public void HookReportButton_AfterAbilityUsedInMeeting_IncrementsRemainingEmergencies()
	{
		// Arrange
		InvestigatorOfficeManager manager = new();
		manager.CreateRoleAllOption();
		InvestigatorApprentice.InvestigatorApprenticeOptionHolder option = new()
		{
			HasOtherVision = true,
			Vision = 2.0f,
			HasOtherButton = true,
			HasOtherButtonNum = 1,
		};
		InvestigatorApprentice role = new(manager.Loader, 1, option);
		typeof(InvestigatorApprentice)
			.GetField("useAbility", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!
			.SetValue(role, true);
		this.context.LocalPlayerMock.SetupProperty(p => p.RemainingEmergencies, 1);

		// Act
		role.ResetOnMeetingStart();
		role.HookReportButton(this.context.LocalPlayerMock.Object, this.context.LocalPlayerInfoMock.Object);

		// Assert
		Assert.Equal(2, this.context.LocalPlayerMock.Object.RemainingEmergencies);
	}

	[Fact]
	public void CreateAbility_LoadsMeetingSpriteAndCreatesCountButton()
	{
		// Arrange
		this.context.AddCachedAssetBundle(
			string.Format(ExtremeRoles.Resources.ObjectPath.AssetPlace, ExtremeRoles.Resources.ObjectPath.Meeting.ToLower()),
			new Mock<UnityEngine.Sprite>(IntPtr.Zero).Object);
		InvestigatorOfficeManager manager = new();
		manager.CreateRoleAllOption();
		OptionManager.Instance.TryGetCategory(
			OptionTab.CombinationTab,
			ExtremeRoleManager.GetCombRoleGroupId(CombinationRoleType.InvestigatorOffice),
			out var cate);
		var loader = new ExtremeRoles.Module.CustomOption.OptionLoadWrapper(cate!, 2 * ExtremeRoleManager.OptionOffsetPerRole);
		InvestigatorApprentice role = new(loader, 1, default);

		// Act
		role.CreateAbility();

		// Assert
		Assert.NotNull(role.Button);
	}

	[Fact]
	public void IsAbilityUse_AndUseAbility_WhenNoConsoleOrCamera_ReturnFalse()
	{
		// Arrange
		var prevFind = MockObjectFindObjectsOfTypeHelper3.Instance;
		var prevOpts = MockGameOptionsManagerget_InstanceHelper.Instance;
		Mock<MockObjectFindObjectsOfTypeHelper3> emptyFind = new();
		emptyFind.Setup(f => f.Invoke<SystemConsole>()).Returns(new Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppReferenceArray<SystemConsole>(0));
		MockObjectFindObjectsOfTypeHelper3.Instance = emptyFind.Object;
		Mock<AmongUs.GameOptions.IGameOptions> opts = new(IntPtr.Zero);
		opts.Setup(o => o.GetByte(AmongUs.GameOptions.ByteOptionNames.MapId)).Returns((byte)0);
		Mock<GameOptionsManager> mgr = new(IntPtr.Zero);
		mgr.SetupGet(m => m.CurrentGameOptions).Returns(opts.Object);
		Mock<MockGameOptionsManagerget_InstanceHelper> optsHelper = new();
		optsHelper.Setup(h => h.Invoke()).Returns(mgr.Object);
		MockGameOptionsManagerget_InstanceHelper.Instance = optsHelper.Object;
		try
		{
			InvestigatorOfficeManager manager = new();
			manager.CreateRoleAllOption();
			InvestigatorApprentice role = new(manager.Loader, 1, default);

			// Act
			bool canUse = role.IsAbilityUse();
			bool used = role.UseAbility();
			role.ResetOnMeetingEnd(null);
			role.HookBodyReport(this.context.LocalPlayerMock.Object, this.context.LocalPlayerInfoMock.Object, this.context.LocalPlayerInfoMock.Object);

			// Assert
			Assert.True(canUse);
			Assert.False(used);
		}
		finally
		{
			MockObjectFindObjectsOfTypeHelper3.Instance = prevFind!;
			MockGameOptionsManagerget_InstanceHelper.Instance = prevOpts!;
		}
	}

	[Fact]
	public void ChangeToDetectiveApprentice_WhenAnotherRoleExists_PreservesAndRebindsAnotherRole()
	{
		// Arrange
		this.context.EnsureShipState();
		InvestigatorOfficeManager manager = new();
		manager.CreateRoleAllOption();
		Investigator inv = Assert.IsType<Investigator>(manager.Roles[0]);
		inv.SetControlId(3);
		inv.Initialize();
		inv.CanHasAnotherRole = true;
		ExtremeRoles.Roles.Solo.Crewmate.SpecialCrew another = new();
		inv.AnotherRole = another;
		ExtremeRoleManager.GameRole[1] = inv;

		// Act
		InvestigatorApprentice.ChangeToDetectiveApprentice(1);

		// Assert
		InvestigatorApprentice upgraded = Assert.IsType<InvestigatorApprentice>(ExtremeRoleManager.GameRole[1]);
		Assert.Same(another, upgraded.AnotherRole);
		Assert.Equal(another.Core.Team, upgraded.Core.Team);
	}

	private static void setMinigame(Minigame? minigame)
	{
		Mock<MockMinigameget_InstanceHelper> helper = new();
		helper.Setup(h => h.Invoke()).Returns(minigame!);
		MockMinigameget_InstanceHelper.Instance = helper.Object;
	}
}
