using System;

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
public sealed class TimeBreakerTests : IDisposable
{
	private readonly RoleTestContext context;

	public TimeBreakerTests()
	{
		this.context = new RoleTestContext();
		this.context.AddCachedRoleSpriteBundle(ExtremeRoleId.TimeBreaker);
		this.context.SetShipStatus(new Mock<ShipStatus>(IntPtr.Zero).Object);
	}

	public void Dispose()
	{
		this.context.Dispose();
	}

	[Fact]
	public void CreateRoleAllOption_AndInitialize_RegistersSystemWithOptions()
	{
		// Arrange
		int groupId = ExtremeRoleManager.GetRoleGroupId(ExtremeRoleId.TimeBreaker);
		TimeBreaker role = new();
		role.CreateRoleAllOption();
		this.context.SetOptionSelection(role.Loader, TimeBreaker.Opt.EffectImp, 0);
		this.context.SetOptionSelection(role.Loader, TimeBreaker.Opt.EffectMarlin, 1);
		this.context.SetOptionSelection(role.Loader, TimeBreaker.Opt.IsActiveScreen, 0);

		// Act
		role.Initialize();

		// Assert
		bool exists = OptionManager.Instance.TryGetCategory(OptionTab.ImpostorTab, groupId, out var category);
		Assert.True(exists);
		Assert.NotNull(category);
		Assert.True(ExtremeSystemTypeManager.Instance.TryGet<TimeBreakerTimeBreakSystem>(
			ExtremeSystemType.TimeBreakerTimeBreakSystem, out _));
	}

	[Fact]
	public void CreateAbility_IsAbilityUse_AndUseAbility_CoverAllBranches()
	{
		// Arrange
		TimeBreaker role = new();
		role.CreateRoleAllOption();
		role.Initialize();
		ExtremeRoleManager.GameRole[1] = role;
		this.context.ClientMock.SetupGet(c => c.AmHost).Returns(false);
		this.context.ResetRpcBuffers();

		// Act
		role.CreateAbility();
		bool canUse = role.IsAbilityUse();
		this.context.LocalPlayerMock.SetupGet(p => p.CanMove).Returns(false);
		bool cannotUse = role.IsAbilityUse();
		var allSystems = (System.Collections.Generic.Dictionary<ExtremeSystemType, ExtremeRoles.Module.Interface.IExtremeSystemType>)
			typeof(ExtremeSystemTypeManager)
				.GetField("allSystems", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!
				.GetValue(ExtremeSystemTypeManager.Instance)!;
		allSystems.Remove(ExtremeSystemType.TimeBreakerTimeBreakSystem);
		bool used = role.UseAbility();
		role.ResetOnMeetingStart();
		role.ResetOnMeetingEnd(null);

		// Assert
		Assert.NotNull(role.Button);
		Assert.True(canUse);
		Assert.False(cannotUse);
		Assert.True(used);
		Assert.True(this.context.StartRpcCallCount >= 1);
	}
}
