using System;
using System.Reflection;

using Moq;
using Xunit;

using ExtremeRoles.Module.CustomOption;
using ExtremeRoles.Module.SystemType;
using ExtremeRoles.Module.SystemType.Roles;
using ExtremeRoles.Roles;
using ExtremeRoles.Roles.Solo.Impostor;

#nullable enable

namespace ExtremeRoles.UnitTest.Roles.Solo.Impostor;

[Collection(nameof(MockSetupHelper.SetupUnityCommonMocks))]
public sealed class TeroristTests : IDisposable
{
	private readonly RoleTestContext context;

	public TeroristTests()
	{
		this.context = new RoleTestContext();
		this.context.AddCachedRoleSpriteBundle(ExtremeRoleId.Terorist);
		Mock<ShipStatus> ship = new(IntPtr.Zero);
		Mock<Il2CppSystem.Collections.Generic.Dictionary<SystemTypes, ISystemType>> systems = new(IntPtr.Zero);
		ship.SetupGet(s => s.Systems).Returns(systems.Object);
		this.context.SetShipStatus(ship.Object);
	}

	public void Dispose()
	{
		this.context.Dispose();
	}

	[Fact]
	public void CreateRoleAllOption_AndCreateAbility_RegisterSystemAndButton()
	{
		// Arrange
		int groupId = ExtremeRoleManager.GetRoleGroupId(ExtremeRoleId.Terorist);
		Terorist role = createInitializedTerorist(canActiveOther: false);

		// Act
		role.CreateAbility();

		// Assert
		bool exists = OptionManager.Instance.TryGetCategory(OptionTab.ImpostorTab, groupId, out var category);
		Assert.True(exists);
		Assert.NotNull(category);
		Assert.NotNull(role.Button);
		Assert.True(ExtremeSystemTypeManager.Instance.TryGet<TeroristTeroSabotageSystem>(
			TeroristTeroSabotageSystem.SystemType, out _));
	}

	[Fact]
	public void IsAbilityUse_RespectsSaboSystemStateAndCanActiveOtherOption()
	{
		// Arrange
		Terorist uninit = new();
		Terorist strict = createInitializedTerorist(canActiveOther: false);
		Terorist lenient = createInitializedTerorist(canActiveOther: true);

		Mock<SabotageSystemType> saboMock = new(IntPtr.Zero);
		FieldInfo saboField = typeof(Terorist).GetField("saboSystem", BindingFlags.NonPublic | BindingFlags.Instance)!;
		saboField.SetValue(strict, saboMock.Object);
		saboField.SetValue(lenient, saboMock.Object);

		// Act - no active sabotage
		saboMock.SetupGet(s => s.AnyActive).Returns(false);
		bool uninitUse = uninit.IsAbilityUse();
		bool strictNoSabo = strict.IsAbilityUse();

		// Act - active sabotage
		saboMock.SetupGet(s => s.AnyActive).Returns(true);
		bool strictWithSabo = strict.IsAbilityUse();
		bool lenientWithSabo = lenient.IsAbilityUse();

		// Act - cannot move
		this.context.LocalPlayerMock.SetupGet(p => p.CanMove).Returns(false);
		bool immovable = lenient.IsAbilityUse();

		// Assert
		Assert.False(uninitUse);
		Assert.True(strictNoSabo);
		Assert.False(strictWithSabo);
		Assert.True(lenientWithSabo);
		Assert.False(immovable);
	}

	[Fact]
	public void UseAbility_SendsSetupRpc_AndResetsDoNotThrow()
	{
		// Arrange
		Terorist role = createInitializedTerorist(canActiveOther: false);
		var allSystems = (System.Collections.Generic.Dictionary<ExtremeSystemType, ExtremeRoles.Module.Interface.IExtremeSystemType>)
			typeof(ExtremeSystemTypeManager)
				.GetField("allSystems", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!
				.GetValue(ExtremeSystemTypeManager.Instance)!;
		allSystems.Remove(TeroristTeroSabotageSystem.SystemType);
		this.context.ClientMock.SetupGet(c => c.AmHost).Returns(false);
		this.context.ResetRpcBuffers();

		// Act
		bool used = role.UseAbility();
		role.ResetOnMeetingStart();
		role.ResetOnMeetingEnd(null);

		// Assert
		Assert.True(used);
		Assert.True(this.context.StartRpcCallCount >= 1);
		Assert.Contains((byte)TeroristTeroSabotageSystem.Ops.Setup, this.context.LastSentSystemBytes);
	}

	private static Terorist createInitializedTerorist(bool canActiveOther)
	{
		Terorist role = new();
		role.CreateRoleAllOption();
		if (role.Loader.TryGet(Terorist.TeroristOption.CanActiveOtherSabotage, out var opt) && opt is not null)
		{
			opt.Selection = canActiveOther ? 1 : 0;
		}
		role.Initialize();
		return role;
	}
}
