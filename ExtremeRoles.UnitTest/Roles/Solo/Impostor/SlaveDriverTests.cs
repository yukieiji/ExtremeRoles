using System;
using System.Reflection;

using Xunit;

using ExtremeRoles.Module;
using ExtremeRoles.Module.CustomOption;
using ExtremeRoles.Module.Interface;
using ExtremeRoles.Roles;
using ExtremeRoles.Roles.API.Interface;
using ExtremeRoles.Roles.Solo.Crewmate;
using ExtremeRoles.Roles.Solo.Impostor;

#nullable enable

namespace ExtremeRoles.UnitTest.Roles.Solo.Impostor;

[Collection(nameof(MockSetupHelper.SetupUnityCommonMocks))]
public sealed class SlaveDriverTests : IDisposable
{
	private readonly RoleTestContext context;

	public SlaveDriverTests()
	{
		this.context = new RoleTestContext();
	}

	public void Dispose()
	{
		this.context.Dispose();
	}

	[Fact]
	public void CreateRoleAllOption_CreatesExpectedDefaultOptions()
	{
		// Arrange
		int groupId = ExtremeRoleManager.GetRoleGroupId(ExtremeRoleId.SlaveDriver);
		SlaveDriver role = new();

		// Act
		role.CreateRoleAllOption();

		// Assert
		bool exists = OptionManager.Instance.TryGetCategory(OptionTab.ImpostorTab, groupId, out var category);
		Assert.True(exists);
		Assert.NotNull(category);
		Assert.True(role.Loader.GetValue<SlaveDriver.SlaveDriverOption, bool>(SlaveDriver.SlaveDriverOption.CanSeeTaskBar));
		Assert.Equal(2, role.Loader.GetValue<RoleAbilityCommonOption, int>(RoleAbilityCommonOption.AbilityCount));
		Assert.Equal(2, role.Loader.GetValue<SlaveDriver.SlaveDriverOption, int>(SlaveDriver.SlaveDriverOption.RevartTaskNum));
		Assert.Equal(0.75f, role.Loader.GetValue<SlaveDriver.SlaveDriverOption, float>(SlaveDriver.SlaveDriverOption.Range), 2);
	}

	[Fact]
	public void UseAbility_AddsTargetAndDisplaysStarNameTag()
	{
		// Arrange
		SlaveDriver role = new();
		role.CreateRoleAllOption();
		role.Initialize();
		FieldInfo targetField = typeof(SlaveDriver).GetField("target", BindingFlags.NonPublic | BindingFlags.Instance)!;
		targetField.SetValue(role, (byte)2);
		SpecialCrew otherRole = new();

		// Act
		bool used = role.UseAbility();
		string targetTag = role.GetRolePlayerNameTag(otherRole, 2);
		string nonTargetTag = role.GetRolePlayerNameTag(otherRole, 3);

		// Assert
		Assert.True(used);
		Assert.Contains("★", targetTag);
		Assert.Equal(string.Empty, nonTargetTag);
	}

	[Fact]
	public void HarassmentReportSerializer_HasExpectedMetadataAndMessage()
	{
		// Arrange
		SlaveDriver.HarassmentReportSerializer serializer = new();

		// Act
		string text = serializer.ToString();

		// Assert
		Assert.Equal(StringSerializerType.SlaveDriverHarassment, serializer.Type);
		Assert.True(serializer.IsRpc);
		Assert.Equal("SlaveDriverReportMessage", text);
	}
}
