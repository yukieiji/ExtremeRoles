using System;

using Il2CppInterop.Runtime.InteropTypes.Arrays;
using Moq;
using UnityEngine;
using Xunit;

using ExtremeRoles.Module.CustomOption;
using ExtremeRoles.Roles;
using ExtremeRoles.Roles.Solo.Impostor;

#nullable enable

namespace ExtremeRoles.UnitTest.Roles.Solo.Impostor;

[Collection(nameof(MockSetupHelper.SetupUnityCommonMocks))]
public sealed class UnderWarperTests : IDisposable
{
	private readonly RoleTestContext context;
	private readonly MockExtensionsToTextColorHelper? previousToTextColorHelper;

	public UnderWarperTests()
	{
		this.previousToTextColorHelper = MockExtensionsToTextColorHelper.Instance;
		this.context = new RoleTestContext();
		this.context.SetShipStatus(new Mock<ShipStatus>(IntPtr.Zero).Object);
		this.context.SetLobbyMode(false);
		Mock<MockExtensionsToTextColorHelper> textColor = new();
		textColor.Setup(h => h.Invoke(It.IsAny<Color>())).Returns("<color=#FF0000>");
		MockExtensionsToTextColorHelper.Instance = textColor.Object;
	}

	public void Dispose()
	{
		MockExtensionsToTextColorHelper.Instance = this.previousToTextColorHelper!;
		this.context.Dispose();
	}

	[Fact]
	public void CreateRoleAllOption_AndAwakeTransitions_CoverKillThresholdsAndMeetingEnd()
	{
		// Arrange
		int groupId = ExtremeRoleManager.GetRoleGroupId(ExtremeRoleId.UnderWarper);
		UnderWarper role = new();
		role.CreateRoleAllOption();
		this.context.SetOptionSelection(role.Loader, UnderWarper.UnderWarperOption.AwakeKillCount, 1);
		this.context.SetOptionSelection(role.Loader, UnderWarper.UnderWarperOption.VentLinkKillCout, 1);
		this.context.SetOptionSelection(role.Loader, UnderWarper.UnderWarperOption.NoVentAnimeKillCout, 1);
		this.context.SetOptionSelection(role.Loader, UnderWarper.UnderWarperOption.WallHackVent, 1);
		role.Initialize();
		ExtremeRoleManager.GameRole[1] = role;

		Mock<Vent> vent = new(IntPtr.Zero);
		Mock<ShipStatus> ship = new(IntPtr.Zero);
		ship.SetupGet(s => s.AllVents).Returns(new Il2CppReferenceArray<Vent>([vent.Object]));
		this.context.SetShipStatus(ship.Object);

		var (victim, _) = RoleTestContext.CreatePlayerMock(2, "Victim", Vector3.zero, false, false);

		// Act - before kill (unawaked)
		bool awakeBefore = role.IsAwake;
		bool noAnimBefore = UnderWarper.IsNoAnimateVent;
		bool wallHackBefore = UnderWarper.IsWallHackVent;
		string disguisedName = role.GetColoredRoleName(false);
		Color disguisedColor = role.GetNameColor(false);
		string disguisedDesc = role.GetFullDescription();
		string disguisedImportant = role.GetImportantText();
		string disguisedIntro = role.GetIntroDescription();
		string fakeOpt = role.GetFakeOptionString();

		// Act - after 1 kill + meeting end (awaked)
		role.TryRolePlayerKillTo(this.context.LocalPlayerMock.Object, victim.Object);
		role.ResetOnMeetingStart();
		role.ResetOnMeetingEnd(null);
		bool awakeAfter = role.IsAwake;
		bool noAnimAfter = UnderWarper.IsNoAnimateVent;
		bool wallHackAfter = UnderWarper.IsWallHackVent;
		string truthName = role.GetColoredRoleName(true);
		string awakeDesc = role.GetFullDescription();
		string awakeImportant = role.GetImportantText();
		string awakeIntro = role.GetIntroDescription();

		// Assert
		bool exists = OptionManager.Instance.TryGetCategory(OptionTab.ImpostorTab, groupId, out var category);
		Assert.True(exists);
		Assert.NotNull(category);
		Assert.False(awakeBefore);
		Assert.False(noAnimBefore);
		Assert.False(wallHackBefore);
		Assert.Contains("Impostor", disguisedName);
		Assert.Equal(Palette.ImpostorRed, disguisedColor);
		Assert.Contains("Impostor", disguisedDesc);
		Assert.NotEmpty(disguisedImportant);
		Assert.NotEmpty(disguisedIntro);
		Assert.Equal(string.Empty, fakeOpt);
		Assert.True(awakeAfter);
		Assert.True(noAnimAfter);
		Assert.True(wallHackAfter);
		Assert.Contains("UnderWarper", truthName);
		Assert.Contains("UnderWarper", awakeDesc);
		Assert.NotEmpty(awakeImportant);
		Assert.NotEmpty(awakeIntro);
	}

	[Fact]
	public void UseVentWithNoAnimation_WhenVentOrPlayerMissing_ReturnsEarly()
	{
		// Arrange
		Mock<ShipStatus> ship = new(IntPtr.Zero);
		ship.SetupGet(s => s.AllVents).Returns(new Il2CppReferenceArray<Vent>(0));
		this.context.SetShipStatus(ship.Object);

		// Act & Assert (no throw, LocalPlayer not affected)
		UnderWarper.UseVentWithNoAnimation(99, 1, true);
		UnderWarper.UseVentWithNoAnimation(1, 1, false);
		Assert.False(this.context.LocalPlayerMock.Object.inVent);
	}

	[Fact]
	public void RoleSpecificInit_WithZeroThresholds_AwakesImmediately()
	{
		// Arrange
		UnderWarper role = new();
		role.CreateRoleAllOption();
		this.context.SetOptionSelection(role.Loader, UnderWarper.UnderWarperOption.AwakeKillCount, 0);
		this.context.SetOptionSelection(role.Loader, UnderWarper.UnderWarperOption.VentLinkKillCout, 0);
		this.context.SetOptionSelection(role.Loader, UnderWarper.UnderWarperOption.NoVentAnimeKillCout, 0);
		role.Initialize();
		Mock<ShipStatus> ship = new(IntPtr.Zero);
		ship.SetupGet(s => s.AllVents).Returns(new Il2CppReferenceArray<Vent>(0));
		this.context.SetShipStatus(ship.Object);

		// Act
		role.IntroBeginSetUp();
		role.IntroEndSetUp();
		role.Update(this.context.LocalPlayerMock.Object);

		// Assert
		Assert.True(role.IsAwake);
		Assert.True(role.IsNoVentAnime);
	}

	[Fact]
	public void UseVentWithNoAnimation_EnterAndExit_TogglePlayerState()
	{
		// Arrange
		Mock<Vent> vent = new(IntPtr.Zero);
		vent.SetupGet(v => v.Id).Returns(7);
		vent.SetupGet(v => v.Offset).Returns(Vector3.zero);
		Mock<Transform> ventTrans = new(IntPtr.Zero);
		ventTrans.SetupGet(t => t.position).Returns(new Vector3(2f, 3f, 0f));
		vent.SetupGet(v => v.transform).Returns(ventTrans.Object);
		Mock<ShipStatus> ship = new(IntPtr.Zero);
		ship.SetupGet(s => s.AllVents).Returns(new Il2CppReferenceArray<Vent>([vent.Object]));
		this.context.SetShipStatus(ship.Object);

		Mock<PlayerPhysics> physics = new(IntPtr.Zero);
		Mock<SpecialInputHandler> inputHandler = new(IntPtr.Zero);
		physics.SetupGet(p => p.inputHandler).Returns(inputHandler.Object);
		Mock<CosmeticsLayer> cosmetics = new(IntPtr.Zero);
		Mock<CustomNetworkTransform> netTrans = new(IntPtr.Zero);

		var (p2, _) = RoleTestContext.CreatePlayerMock(2, "UW", Vector3.zero, false, false);
		p2.SetupGet(p => p.AmOwner).Returns(false);
		p2.SetupGet(p => p.MyPhysics).Returns(physics.Object);
		p2.SetupGet(p => p.cosmetics).Returns(cosmetics.Object);
		p2.SetupGet(p => p.NetTransform).Returns(netTrans.Object);
		Mock<Il2CppSystem.Collections.Generic.List<RoleEffectAnimation>> animList = new(IntPtr.Zero);
		animList.Setup(l => l.ForEach(It.IsAny<Il2CppSystem.Action<RoleEffectAnimation>>()));
		p2.SetupGet(p => p.currentRoleAnimations).Returns(animList.Object);
		p2.SetupProperty(p => p.moveable, true);
		p2.SetupProperty(p => p.Visible, true);
		p2.SetupProperty(p => p.inVent, false);
		ExtremeRoles.Performance.PlayerCache.AddPlayerControl(p2.Object);
		var prevActionHelper = Il2CppSystem.MockActionop_ImplicitHelper<RoleEffectAnimation>.Instance;
		Mock<Il2CppSystem.MockActionop_ImplicitHelper<RoleEffectAnimation>> actionHelper = new();
		actionHelper.Setup(h => h.Invoke(It.IsAny<Action<RoleEffectAnimation>>()))
			.Returns((Action<RoleEffectAnimation> _) => null!);
		Il2CppSystem.MockActionop_ImplicitHelper<RoleEffectAnimation>.Instance = actionHelper.Object;
		this.context.ResetRpcBuffers();

		// Act - enter & exit via RPC helper
		bool inVentAfterEnter;
		bool visibleAfterEnter;
		bool moveableAfterEnter;
		bool inVentAfterExit;
		bool visibleAfterExit;
		bool moveableAfterExit;
		try
		{
			UnderWarper.RpcUseVentWithNoAnimation(p2.Object, 7, true);
			inVentAfterEnter = p2.Object.inVent;
			visibleAfterEnter = p2.Object.Visible;
			moveableAfterEnter = p2.Object.moveable;

			UnderWarper.UseVentWithNoAnimation(2, 7, false);
			inVentAfterExit = p2.Object.inVent;
			visibleAfterExit = p2.Object.Visible;
			moveableAfterExit = p2.Object.moveable;
		}
		finally
		{
			Il2CppSystem.MockActionop_ImplicitHelper<RoleEffectAnimation>.Instance = prevActionHelper!;
		}

		// Assert
		Assert.True(inVentAfterEnter);
		Assert.False(visibleAfterEnter);
		Assert.False(moveableAfterEnter);
		Assert.False(inVentAfterExit);
		Assert.True(visibleAfterExit);
		Assert.True(moveableAfterExit);
		Assert.True(this.context.StartRpcCallCount >= 1);
	}
}
