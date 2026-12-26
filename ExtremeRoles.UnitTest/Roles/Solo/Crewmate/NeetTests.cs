using System;
using System.Collections.Generic;

using Moq;
using Xunit;

using ExtremeRoles.Module.CustomOption;
using ExtremeRoles.Module.CustomOption.Interfaces;
using ExtremeRoles.Roles;
using ExtremeRoles.Roles.API;
using ExtremeRoles.Roles.Solo.Crewmate;

#nullable enable

namespace ExtremeRoles.UnitTest.Roles.Solo.Crewmate;

[Collection(nameof(MockSetupHelper.SetupUnityCommonMocks))]
public sealed class NeetTests : IDisposable
{
	private readonly MockDestroyableSingletonget_InstanceHelper<TranslationController>? previousTranslationHelper;
	private readonly MockDestroyableSingletonget_InstanceExistsHelper<TranslationController>? previousTranslationExistsHelper;
	private readonly MockGameOptionsManagerget_InstanceHelper? previousGameOptionsHelper;
	private readonly List<(IOption option, int selection)> savedOptionSelections = [];

	public NeetTests()
	{
		this.previousTranslationHelper = MockDestroyableSingletonget_InstanceHelper<TranslationController>.Instance;
		this.previousTranslationExistsHelper = MockDestroyableSingletonget_InstanceExistsHelper<TranslationController>.Instance;
		this.previousGameOptionsHelper = MockGameOptionsManagerget_InstanceHelper.Instance;
		try
		{
			MockSetupHelper.SetupUnityCommonMocks();
			MockSetupHelper.SetupGameOptionsManagerMock();
			MockSetupHelper.SetupOptionManager();

			Mock<TranslationController> mockTranslation = MockSetupHelper.SetupDestroyableSingletonMock<TranslationController>();
			mockTranslation
				.Setup(t => t.GetString(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<Il2CppSystem.Object[]>()))
				.Returns((string id, string defaultStr, Il2CppSystem.Object[] _) => !string.IsNullOrEmpty(defaultStr) ? defaultStr : id);
		}
		catch
		{
			Dispose();
			throw;
		}
	}

	public void Dispose()
	{
		for (int i = this.savedOptionSelections.Count - 1; i >= 0; i--)
		{
			var (option, selection) = this.savedOptionSelections[i];
			option.Selection = selection;
		}
		this.savedOptionSelections.Clear();

		MockGameOptionsManagerget_InstanceHelper.Instance = this.previousGameOptionsHelper!;
		MockDestroyableSingletonget_InstanceHelper<TranslationController>.Instance = this.previousTranslationHelper!;
		MockDestroyableSingletonget_InstanceExistsHelper<TranslationController>.Instance = this.previousTranslationExistsHelper!;
	}

	[Fact]
	public void CreateRoleAllOption_CreatesExpectedDefaultOptions()
	{
		// Arrange
		int groupId = ExtremeRoleManager.GetRoleGroupId(ExtremeRoleId.Neet);
		Neet role = new();

		// Act
		role.CreateRoleAllOption();

		// Assert
		bool exists = OptionManager.Instance.TryGetCategory(OptionTab.CrewmateTab, groupId, out var category);
		Assert.True(exists);
		Assert.NotNull(category);
		Assert.False(role.Loader.GetValue<Neet.NeetOption, bool>(Neet.NeetOption.CanCallMeeting));
		Assert.False(role.Loader.GetValue<Neet.NeetOption, bool>(Neet.NeetOption.CanRepairSabotage));
		Assert.False(role.Loader.GetValue<Neet.NeetOption, bool>(Neet.NeetOption.IsNeutral));
		Assert.False(role.Loader.GetValue<Neet.NeetOption, bool>(Neet.NeetOption.HasTask));
	}

	[Theory]
	[InlineData(false, false, false, false, ExtremeRoleType.Crewmate)]
	[InlineData(true, true, true, false, ExtremeRoleType.Crewmate)]
	[InlineData(true, false, false, true, ExtremeRoleType.Neutral)]
	[InlineData(false, true, true, true, ExtremeRoleType.Neutral)]
	public void RoleSpecificInit_AppliesOptionValuesAndTeam(
		bool canCallMeeting,
		bool canRepairSabotage,
		bool hasTask,
		bool isNeutral,
		ExtremeRoleType expectedTeam)
	{
		// Arrange
		Neet role = new();
		role.CreateRoleAllOption();
		setOptionSelection(role.Loader, Neet.NeetOption.CanCallMeeting, canCallMeeting ? 1 : 0);
		setOptionSelection(role.Loader, Neet.NeetOption.CanRepairSabotage, canRepairSabotage ? 1 : 0);
		setOptionSelection(role.Loader, Neet.NeetOption.HasTask, hasTask ? 1 : 0);
		setOptionSelection(role.Loader, Neet.NeetOption.IsNeutral, isNeutral ? 1 : 0);

		// Act
		role.Initialize();

		// Assert
		Assert.Equal(canCallMeeting, role.CanCallMeeting);
		Assert.Equal(canRepairSabotage, role.CanRepairSabotage);
		Assert.Equal(hasTask, role.HasTask);
		Assert.Equal(expectedTeam, role.Core.Team);
	}

	[Fact]
	public void GetFullDescription_WhenNeutral_ReturnsNeutralFullDescription()
	{
		// Arrange
		Neet role = new();
		role.CreateRoleAllOption();
		setOptionSelection(role.Loader, Neet.NeetOption.IsNeutral, 1);
		role.Initialize();

		// Act
		string description = role.GetFullDescription();

		// Assert
		Assert.Equal("NeetNeutralFullDescription", description);
	}

	[Fact]
	public void GetFullDescription_WhenCrewmate_ReturnsBaseFullDescription()
	{
		// Arrange
		Neet role = new();
		role.CreateRoleAllOption();
		setOptionSelection(role.Loader, Neet.NeetOption.IsNeutral, 0);
		role.Initialize();

		// Act
		string description = role.GetFullDescription();

		// Assert
		Assert.Equal("NeetFullDescription", description);
	}

	private void setOptionSelection<T>(IOptionLoader loader, T optionKey, int selection) where T : struct, Enum
	{
		if (!loader.TryGet(optionKey, out IOption? option) || option is null)
		{
			throw new InvalidOperationException($"Option key '{optionKey}' was not found in loader.");
		}
		this.savedOptionSelections.Add((option, option.Selection));
		option.Selection = selection;
	}
}
