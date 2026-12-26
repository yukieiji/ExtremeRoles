using System;

using AmongUs.GameOptions;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using Moq;
using UnityEngine;
using Xunit;

using ExtremeRoles.Module.CustomOption;
using ExtremeRoles.Resources;
using ExtremeRoles.Roles;
using ExtremeRoles.Roles.Combination.InvestigatorOffice;
using ExtremeRoles.Roles.Solo.Crewmate;

#nullable enable

namespace ExtremeRoles.UnitTest.Roles.Combination;

[Collection(nameof(MockSetupHelper.SetupUnityCommonMocks))]
public sealed class InvestigatorApprenticeTests : IDisposable
{
	private readonly RoleTestContext context;
	private readonly MockMinigameget_InstanceHelper? previousMinigameHelper;
	private readonly MockObjectFindObjectsOfTypeHelper3? previousFindObjects;

	public InvestigatorApprenticeTests()
	{
		this.previousMinigameHelper = MockMinigameget_InstanceHelper.Instance;
		this.previousFindObjects = MockObjectFindObjectsOfTypeHelper3.Instance;
		this.context = new RoleTestContext();
		try
		{
			this.context.AddCachedAssetBundle(
				string.Format(ObjectPath.AssetPlace, ObjectPath.Meeting.ToLower()),
				new Mock<Sprite>(IntPtr.Zero).Object);
			setMinigame(null);
		}
		catch
		{
			Dispose();
			throw;
		}
	}

	public void Dispose()
	{
		MockMinigameget_InstanceHelper.Instance = this.previousMinigameHelper!;
		MockObjectFindObjectsOfTypeHelper3.Instance = this.previousFindObjects!;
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

	[Theory]
	[InlineData(false, false)]
	[InlineData(true, true)]
	public void IsOpen_ReflectsMinigameInstanceState(bool hasMinigame, bool expected)
	{
		// Arrange
		InvestigatorApprentice role = createApprentice(default);
		setMinigame(hasMinigame ? new Mock<Minigame>(IntPtr.Zero).Object : null);

		// Act
		bool open = role.IsOpen();

		// Assert
		Assert.Equal(expected, open);
	}

	[Fact]
	public void CleanUp_WhenMeetingMinigameOpenedViaUseAbility_ClosesMinigame()
	{
		// Arrange
		InvestigatorApprentice role = createApprentice(default);
		Mock<Minigame> minigame = setupEmergencyConsoleAndMap();
		role.UseAbility();

		// Act
		role.CleanUp();

		// Assert
		minigame.Verify(m => m.Close(), Times.Once);
	}

	[Fact]
	public void HookReportButton_AfterAbilityUsedInMeeting_IncrementsRemainingEmergencies()
	{
		// Arrange
		InvestigatorApprentice.InvestigatorApprenticeOptionHolder option = new()
		{
			HasOtherVision = true,
			Vision = 2.0f,
			HasOtherButton = true,
			HasOtherButtonNum = 1,
		};
		InvestigatorApprentice role = createApprentice(option);
		_ = setupEmergencyConsoleAndMap();
		role.UseAbility();
		this.context.LocalPlayerMock.SetupProperty(p => p.RemainingEmergencies, 1);
		role.ResetOnMeetingStart();

		// Act
		role.HookReportButton(this.context.LocalPlayerMock.Object, this.context.LocalPlayerInfoMock.Object);

		// Assert
		Assert.Equal(2, this.context.LocalPlayerMock.Object.RemainingEmergencies);
	}

	[Fact]
	public void CreateAbility_LoadsMeetingSpriteAndCreatesCountButton()
	{
		// Arrange
		InvestigatorApprentice role = createApprentice(default);

		// Act
		role.CreateAbility();

		// Assert
		Assert.NotNull(role.Button);
	}

	[Fact]
	public void IsAbilityUse_WhenCommonUseAllowedAndNoMinigame_ReturnsTrue()
	{
		// Arrange
		InvestigatorApprentice role = createApprentice(default);

		// Act
		bool canUse = role.IsAbilityUse();

		// Assert
		Assert.True(canUse);
	}

	[Fact]
	public void UseAbility_WhenNoEmergencyConsole_ReturnsFalse()
	{
		// Arrange
		Mock<MockObjectFindObjectsOfTypeHelper3> emptyFind = new();
		emptyFind.Setup(f => f.Invoke<SystemConsole>()).Returns(new Il2CppReferenceArray<SystemConsole>(0));
		MockObjectFindObjectsOfTypeHelper3.Instance = emptyFind.Object;
		setupMapId(0);
		InvestigatorApprentice role = createApprentice(default);

		// Act
		bool used = role.UseAbility();

		// Assert
		Assert.False(used);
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
		SpecialCrew another = new();
		inv.AnotherRole = another;
		ExtremeRoleManager.GameRole[1] = inv;

		// Act
		InvestigatorApprentice.ChangeToDetectiveApprentice(1);

		// Assert
		InvestigatorApprentice upgraded = Assert.IsType<InvestigatorApprentice>(ExtremeRoleManager.GameRole[1]);
		Assert.Same(another, upgraded.AnotherRole);
		Assert.Equal(another.Core.Team, upgraded.Core.Team);
	}

	private static InvestigatorApprentice createApprentice(InvestigatorApprentice.InvestigatorApprenticeOptionHolder option)
	{
		InvestigatorOfficeManager manager = new();
		manager.CreateRoleAllOption();
		OptionManager.Instance.TryGetCategory(
			OptionTab.CombinationTab,
			ExtremeRoleManager.GetCombRoleGroupId(CombinationRoleType.InvestigatorOffice),
			out var cate);
		OptionLoadWrapper loader = new(cate!, 2 * ExtremeRoleManager.OptionOffsetPerRole);
		return new InvestigatorApprentice(loader, 1, option);
	}

	private static void setupMapId(byte mapId)
	{
		Mock<IGameOptions> opts = new(IntPtr.Zero);
		opts.Setup(o => o.GetByte(ByteOptionNames.MapId)).Returns(mapId);
		Mock<GameOptionsManager> mgr = new(IntPtr.Zero);
		mgr.SetupGet(m => m.CurrentGameOptions).Returns(opts.Object);
		Mock<MockGameOptionsManagerget_InstanceHelper> optsHelper = new();
		optsHelper.Setup(h => h.Invoke()).Returns(mgr.Object);
		MockGameOptionsManagerget_InstanceHelper.Instance = optsHelper.Object;
	}

	private static Mock<Minigame> setupEmergencyConsoleAndMap()
	{
		setupMapId(0);
		Mock<GameObject> miniGo = new(IntPtr.Zero);
		miniGo.Setup(g => g.SetActive(It.IsAny<bool>()));
		Mock<Transform> miniTrans = new(IntPtr.Zero);
		miniTrans.SetupProperty(t => t.localPosition);
		Mock<Minigame> minigame = new(IntPtr.Zero);
		minigame.SetupGet(m => m.gameObject).Returns(miniGo.Object);
		minigame.SetupGet(m => m.transform).Returns(miniTrans.Object);
		minigame.Setup(m => m.Begin(It.IsAny<PlayerTask>()));
		minigame.Setup(m => m.Close());

		Mock<GameObject> consoleGo = new(IntPtr.Zero);
		consoleGo.SetupGet(g => g.name).Returns("EmergencyConsole");
		Mock<SystemConsole> console = new(IntPtr.Zero);
		console.SetupGet(c => c.gameObject).Returns(consoleGo.Object);
		console.SetupGet(c => c.MinigamePrefab).Returns(minigame.Object);

		Mock<MockObjectFindObjectsOfTypeHelper3> findMock = new();
		findMock.Setup(f => f.Invoke<SystemConsole>()).Returns(new Il2CppReferenceArray<SystemConsole>([console.Object]));
		MockObjectFindObjectsOfTypeHelper3.Instance = findMock.Object;
		return minigame;
	}

	private static void setMinigame(Minigame? minigame)
	{
		Mock<MockMinigameget_InstanceHelper> helper = new();
		helper.Setup(h => h.Invoke()).Returns(minigame!);
		MockMinigameget_InstanceHelper.Instance = helper.Object;
	}
}
