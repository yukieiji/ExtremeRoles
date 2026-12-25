using System;

using Hazel;
using Moq;
using UnityEngine;
using Xunit;

using ExtremeRoles.Module.CustomOption;
using ExtremeRoles.Resources;
using ExtremeRoles.Roles;
using ExtremeRoles.Roles.Solo.Impostor;

#nullable enable

namespace ExtremeRoles.UnitTest.Roles.Solo.Impostor;

[Collection(nameof(MockSetupHelper.SetupUnityCommonMocks))]
public sealed class SlimeTests : IDisposable
{
	private readonly RoleTestContext context;

	public SlimeTests()
	{
		this.context = new RoleTestContext();
		this.context.AddCachedSprite(ObjectPath.SlimeMorph);
		Mock<CosmeticsLayer> cosmetics = new(IntPtr.Zero);
		cosmetics.SetupProperty(c => c.Visible);
		cosmetics.SetupProperty(c => c.lockVisible);
		this.context.LocalPlayerMock.SetupGet(p => p.cosmetics).Returns(cosmetics.Object);
		this.context.SetShipStatus(new Mock<ShipStatus>(IntPtr.Zero).Object);
	}

	public void Dispose()
	{
		this.context.Dispose();
	}

	[Fact]
	public void CreateRoleAllOption_AndCreateAbility_ConfigureDefaultsAndButton()
	{
		// Arrange
		int groupId = ExtremeRoleManager.GetRoleGroupId(ExtremeRoleId.Slime);
		Slime role = createInitializedSlime();

		// Act
		role.CreateAbility();

		// Assert
		bool exists = OptionManager.Instance.TryGetCategory(OptionTab.ImpostorTab, groupId, out var category);
		Assert.True(exists);
		Assert.NotNull(category);
		Assert.False(role.Loader.GetValue<Slime.Option, bool>(Slime.Option.SeeMorphMerlin));
		Assert.NotNull(role.Button);
	}

	[Fact]
	public void IsAbilityActive_ReflectsMoveableAndKillHooks()
	{
		// Arrange
		Slime role = createInitializedSlime();
		this.context.LocalPlayerMock.SetupGet(p => p.moveable).Returns(false);

		// Act
		bool beforeKill = role.IsAbilityActive();
		role.OnStartKill();
		bool duringKill = role.IsAbilityActive();
		role.OnEndKill();
		bool afterKill = role.IsAbilityActive();
		this.context.LocalPlayerMock.SetupGet(p => p.moveable).Returns(true);
		bool whileMoveable = role.IsAbilityActive();

		// Assert
		Assert.False(beforeKill);
		Assert.True(duringKill);
		Assert.False(afterKill);
		Assert.True(whileMoveable);
	}

	[Fact]
	public void CleanUp_AbilityReset_AndResetActions_RestoreVisibilityAndSendRpc()
	{
		// Arrange
		Slime role = createInitializedSlime();
		ExtremeRoleManager.GameRole[1] = role;
		this.context.LocalPlayerMock.Object.cosmetics.Visible = false;
		this.context.LocalPlayerMock.Object.cosmetics.lockVisible = true;
		this.context.ResetRpcBuffers();

		// Act
		role.CleanUp();
		bool visibleAfterCleanUp = this.context.LocalPlayerMock.Object.cosmetics.Visible;
		bool lockAfterCleanUp = this.context.LocalPlayerMock.Object.cosmetics.lockVisible;
		int rpcCount = this.context.StartRpcCallCount;

		// Act - Ability RPC Reset for missing role and valid role
		Mock<MessageReader> resetReaderMock = new(IntPtr.Zero);
		resetReaderMock.SetupSequence(r => r.ReadByte())
			.Returns((byte)Slime.SlimeRpc.Reset)
			.Returns((byte)1);
		MessageReader resetReader = resetReaderMock.Object;
		Slime.Ability(ref resetReader);

		var (killer, _) = RoleTestContext.CreatePlayerMock(2, "Killer", Vector3.zero, false, false);
		role.RolePlayerKilledAction(this.context.LocalPlayerMock.Object, killer.Object);
		role.AllReset(this.context.LocalPlayerMock.Object);
		role.ResetOnMeetingStart();
		role.ResetOnMeetingEnd(null);

		// Assert
		Assert.True(visibleAfterCleanUp);
		Assert.False(lockAfterCleanUp);
		Assert.True(rpcCount >= 1);
		Assert.Contains((byte)Slime.SlimeRpc.Reset, this.context.WrittenBytes);
	}

	[Fact]
	public void IsAbilityUse_AndUseAbility_WhenNoConsole_ReturnFalse()
	{
		// Arrange
		Slime role = createInitializedSlime();
		Mock<ShipStatus> ship = new(IntPtr.Zero);
		ship.SetupGet(s => s.AllConsoles).Returns(new Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppReferenceArray<Console>(0));
		this.context.SetShipStatus(ship.Object);

		// Act
		bool canUse = role.IsAbilityUse();
		bool used = role.UseAbility();

		// Act - Ability RPC Morph with null image returns safely
		Mock<ShipStatus> shipForMorph = new(IntPtr.Zero);
		Mock<Console> emptyConsole = new(IntPtr.Zero);
		shipForMorph.SetupGet(s => s.AllConsoles).Returns(new Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppReferenceArray<Console>([emptyConsole.Object]));
		this.context.SetShipStatus(shipForMorph.Object);
		Mock<MessageReader> morphReaderMock = new(IntPtr.Zero);
		morphReaderMock.SetupSequence(r => r.ReadByte())
			.Returns((byte)Slime.SlimeRpc.Morph)
			.Returns((byte)1);
		morphReaderMock.Setup(r => r.ReadPackedInt32()).Returns(0);
		MessageReader morphReader = morphReaderMock.Object;
		Slime.Ability(ref morphReader);

		// Act - Ability RPC Unknown ignores cleanly
		Mock<MessageReader> unknownReaderMock = new(IntPtr.Zero);
		unknownReaderMock.SetupSequence(r => r.ReadByte())
			.Returns((byte)99)
			.Returns((byte)1);
		MessageReader unknownReader = unknownReaderMock.Object;
		Slime.Ability(ref unknownReader);

		// Act - Marlin blocks ability RPC when SeeMorphMerlin enabled
		this.context.SetOptionSelection(role.Loader, Slime.Option.SeeMorphMerlin, 1);
		role.RolePlayerKilledAction(this.context.LocalPlayerMock.Object, this.context.LocalPlayerMock.Object);
		ExtremeRoleManager.GameRole[2] = new ExtremeRoles.Roles.Combination.Avalon.Marlin();
		this.context.LocalPlayerMock.SetupGet(p => p.PlayerId).Returns((byte)2);
		Mock<MessageReader> marlinMock = new(IntPtr.Zero);
		marlinMock.SetupSequence(r => r.ReadByte())
			.Returns((byte)Slime.SlimeRpc.Reset)
			.Returns((byte)1);
		MessageReader marlinReader = marlinMock.Object;
		Slime.Ability(ref marlinReader);
		this.context.LocalPlayerMock.SetupGet(p => p.PlayerId).Returns((byte)1);

		// Act - IsAbilityUse with valid console
		Mock<Console> consoleMock = new(IntPtr.Zero);
		Mock<SpriteRenderer> imgMock = new(IntPtr.Zero);
		consoleMock.SetupGet(c => c.Image).Returns(imgMock.Object);
		ship.SetupGet(s => s.AllConsoles).Returns(new Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppReferenceArray<Console>([consoleMock.Object]));
		this.context.SetShipStatus(ship.Object);
		bool canUseValid = role.IsAbilityUse();

		// Assert
		Assert.False(canUse);
		Assert.False(used);
		Assert.False(canUseValid);
	}

	private static Slime createInitializedSlime()
	{
		Slime role = new();
		role.CreateRoleAllOption();
		role.Initialize();
		return role;
	}
}
