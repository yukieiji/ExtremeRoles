using System;

using Hazel;
using Moq;
using Xunit;

using ExtremeRoles.Module.CustomOption;
using ExtremeRoles.Module.SystemType;
using ExtremeRoles.Roles;
using ExtremeRoles.Roles.API.Interface;
using ExtremeRoles.Roles.Solo.Impostor;

#nullable enable

namespace ExtremeRoles.UnitTest.Roles.Solo.Impostor;

[Collection(nameof(MockSetupHelper.SetupUnityCommonMocks))]
public sealed class MeryTests : IDisposable
{
	private readonly RoleTestContext context;

	public MeryTests()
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
		int groupId = ExtremeRoleManager.GetRoleGroupId(ExtremeRoleId.Mery);
		Mery role = new();

		// Act
		role.CreateRoleAllOption();

		// Assert
		bool exists = OptionManager.Instance.TryGetCategory(OptionTab.ImpostorTab, groupId, out var category);
		Assert.True(exists);
		Assert.NotNull(category);
		Assert.Equal(3, role.Loader.GetValue<RoleAbilityCommonOption, int>(RoleAbilityCommonOption.AbilityCount));
		Assert.Equal(3, role.Loader.GetValue<Mery.MeryOption, int>(Mery.MeryOption.ActiveNum));
		Assert.Equal(2.0f, role.Loader.GetValue<Mery.MeryOption, float>(Mery.MeryOption.ActiveRange), 2);
	}

	[Fact]
	public void RoleSpecificInit_RegistersHostUpdateSystemAndOptions()
	{
		// Arrange
		Mery role = new();
		role.CreateRoleAllOption();

		// Act
		role.Initialize();

		// Assert
		Assert.Equal(3, role.ActiveNum);
		Assert.Equal(2.0f, role.ActiveRange, 2);
		bool exists = ExtremeSystemTypeManager.Instance.TryGet<HostUpdateSystem>(ExtremeSystemType.HostUpdateSystem, out _);
		Assert.True(exists);
	}

	[Fact]
	public void AbilityRpc_WhenCampMissingOrInvalidRole_DoesNotThrow()
	{
		// Arrange
		Mery role = new();
		role.CreateRoleAllOption();
		role.Initialize();
		Mock<MessageReader> readerMock = new();
		readerMock.SetupSequence(r => r.ReadByte())
			.Returns((byte)Mery.MeryAbility.SetCamp)
			.Returns((byte)99);
		MessageReader reader = readerMock.Object;

		// Act
		Exception? ex = Record.Exception(() => Mery.Ability(ref reader));

		// Assert
		Assert.Null(ex);
	}

	[Fact]
	public void CreateAbility_IsAbilityUse_UseAbility_AndAbilityRpc_CoverBranches()
	{
		// Arrange
		this.context.AddCachedRoleSpriteBundle(ExtremeRoleId.Mery);
		Mery role = new();
		role.CreateRoleAllOption();
		role.Initialize();
		ExtremeRoleManager.GameRole[1] = role;
		// Remove HostUpdateSystem so UseAbility/SetCamp verifies RPC without calling new GameObject("MaryCamp").transform
		var allSystems = (System.Collections.Generic.Dictionary<ExtremeSystemType, ExtremeRoles.Module.Interface.IExtremeSystemType>)
			typeof(ExtremeSystemTypeManager)
				.GetField("allSystems", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!
				.GetValue(ExtremeSystemTypeManager.Instance)!;
		allSystems.Remove(ExtremeSystemType.HostUpdateSystem);

		this.context.ResetRpcBuffers();

		// Act
		role.CreateAbility();
		bool canUse = role.IsAbilityUse();
		bool used = role.UseAbility();
		role.ResetOnMeetingStart();
		role.ResetOnMeetingEnd(null);

		Mock<MessageReader> setReaderMock = new();
		setReaderMock.SetupSequence(r => r.ReadByte())
			.Returns((byte)Mery.MeryAbility.SetCamp)
			.Returns((byte)1);
		setReaderMock.SetupSequence(r => r.ReadSingle()).Returns(1.0f).Returns(2.0f);
		MessageReader setReader = setReaderMock.Object;
		Mery.Ability(ref setReader);

		Mock<MessageReader> activeReaderMock = new();
		activeReaderMock.Setup(r => r.ReadByte()).Returns((byte)Mery.MeryAbility.ActiveCamp);
		activeReaderMock.Setup(r => r.ReadInt32()).Returns(0);
		MessageReader activeReader = activeReaderMock.Object;
		Mery.Ability(ref activeReader);

		Mock<MessageReader> unknownReaderMock = new();
		unknownReaderMock.Setup(r => r.ReadByte()).Returns((byte)99);
		MessageReader unknownReader = unknownReaderMock.Object;
		Mery.Ability(ref unknownReader);

		// Assert
		Assert.NotNull(role.Button);
		Assert.True(canUse);
		Assert.True(used);
		Assert.True(this.context.StartRpcCallCount >= 1);
	}
}
