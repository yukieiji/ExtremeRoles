using System;

using Moq;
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
		InvestigatorApprentice role = new(manager.Loader, 1, default);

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
		InvestigatorApprentice role = new(manager.Loader, 1, default);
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

	private static void setMinigame(Minigame? minigame)
	{
		Mock<MockMinigameget_InstanceHelper> helper = new();
		helper.Setup(h => h.Invoke()).Returns(minigame!);
		MockMinigameget_InstanceHelper.Instance = helper.Object;
	}
}
