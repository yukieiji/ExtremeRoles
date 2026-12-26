using System;
using System.Collections.Generic;

using Hazel;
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
	private readonly List<byte> rpcCommands = [];
	private readonly List<byte> rpcBytes = [];
	private readonly List<int> rpcPackedInts = [];
	private readonly List<bool> rpcBools = [];

	public UnderWarperTests()
	{
		this.previousToTextColorHelper = MockExtensionsToTextColorHelper.Instance;
		this.context = new RoleTestContext();
		try
		{
			this.context.SetShipStatus(new Mock<ShipStatus>(IntPtr.Zero).Object);
			this.context.SetLobbyMode(false);
			Mock<MessageWriter> rpcWriter = new(IntPtr.Zero);
			rpcWriter.Setup(w => w.Write(It.IsAny<byte>())).Callback((byte b) => this.rpcBytes.Add(b));
			rpcWriter.Setup(w => w.WritePacked(It.IsAny<int>())).Callback((int v) => this.rpcPackedInts.Add(v));
			rpcWriter.Setup(w => w.Write(It.IsAny<bool>())).Callback((bool b) => this.rpcBools.Add(b));
			this.context.ClientMock
				.Setup(c => c.StartRpcImmediately(It.IsAny<uint>(), It.IsAny<byte>(), It.IsAny<SendOption>(), It.IsAny<int>()))
				.Callback((uint _, byte cmd, SendOption _, int _) => this.rpcCommands.Add(cmd))
				.Returns(rpcWriter.Object);
			Mock<MockExtensionsToTextColorHelper> textColor = new();
			textColor.Setup(h => h.Invoke(It.IsAny<Color>())).Returns("<color=#FF0000>");
			MockExtensionsToTextColorHelper.Instance = textColor.Object;
		}
		catch
		{
			Dispose();
			throw;
		}
	}

	public void Dispose()
	{
		MockExtensionsToTextColorHelper.Instance = this.previousToTextColorHelper!;
		this.context.Dispose();
	}

	[Fact]
	public void CreateRoleAllOption_CreatesExpectedDefaultOptions()
	{
		// Arrange
		int groupId = ExtremeRoleManager.GetRoleGroupId(ExtremeRoleId.UnderWarper);
		UnderWarper role = new();

		// Act
		role.CreateRoleAllOption();

		// Assert
		bool exists = OptionManager.Instance.TryGetCategory(OptionTab.ImpostorTab, groupId, out var category);
		Assert.True(exists);
		Assert.NotNull(category);
		Assert.Equal(1, role.Loader.GetValue<UnderWarper.UnderWarperOption, int>(UnderWarper.UnderWarperOption.AwakeKillCount));
		Assert.Equal(2, role.Loader.GetValue<UnderWarper.UnderWarperOption, int>(UnderWarper.UnderWarperOption.VentLinkKillCout));
		Assert.Equal(2, role.Loader.GetValue<UnderWarper.UnderWarperOption, int>(UnderWarper.UnderWarperOption.NoVentAnimeKillCout));
		Assert.False(role.Loader.GetValue<UnderWarper.UnderWarperOption, bool>(UnderWarper.UnderWarperOption.WallHackVent));
	}

	[Fact]
	public void GetDisplayInfo_WhenAsleep_ReturnsImpostorDisguise()
	{
		// Arrange
		UnderWarper role = createInitialized(1, 1, 1, wallHack: true);

		// Act
		string name = role.GetColoredRoleName(false);
		Color color = role.GetNameColor(false);
		string desc = role.GetFullDescription();
		string important = role.GetImportantText();
		string intro = role.GetIntroDescription();

		// Assert
		Assert.False(role.IsAwake);
		Assert.Contains("Impostor", name);
		Assert.Equal(Palette.ImpostorRed, color);
		Assert.Contains("Impostor", desc);
		Assert.NotEmpty(important);
		Assert.NotEmpty(intro);
		Assert.Equal(string.Empty, role.GetFakeOptionString());
	}

	[Fact]
	public void GetDisplayInfo_WhenAwake_ReturnsUnderWarperInfo()
	{
		// Arrange
		UnderWarper role = createInitialized(0, 0, 0, wallHack: false);

		// Act
		string name = role.GetColoredRoleName(false);
		string desc = role.GetFullDescription();
		string important = role.GetImportantText();
		string intro = role.GetIntroDescription();

		// Assert
		Assert.True(role.IsAwake);
		Assert.Contains("UnderWarper", name);
		Assert.Contains("UnderWarper", desc);
		Assert.NotEmpty(important);
		Assert.NotEmpty(intro);
	}

	[Fact]
	public void ResetOnMeetingEnd_AfterKillMeetsThresholds_AwakesAndEnablesVentFlags()
	{
		// Arrange
		UnderWarper role = createInitialized(1, 1, 1, wallHack: true);
		Mock<Vent> vent = new(IntPtr.Zero);
		Mock<ShipStatus> ship = new(IntPtr.Zero);
		ship.SetupGet(s => s.AllVents).Returns(new Il2CppReferenceArray<Vent>([vent.Object]));
		this.context.SetShipStatus(ship.Object);
		var (victim, _) = RoleTestContext.CreatePlayerMock(2, "Victim", Vector3.zero, false, false);
		role.TryRolePlayerKillTo(this.context.LocalPlayerMock.Object, victim.Object);

		// Act
		role.ResetOnMeetingEnd(null);

		// Assert
		Assert.True(role.IsAwake);
		Assert.True(UnderWarper.IsNoAnimateVent);
		Assert.True(UnderWarper.IsWallHackVent);
	}

	[Theory]
	[InlineData(1, 1, false, false, false)]
	[InlineData(0, 1, false, false, false)]
	[InlineData(1, 0, true, false, false)]
	[InlineData(0, 0, false, true, false)]
	[InlineData(0, 0, true, true, true)]
	public void StaticVentFlags_ReflectAwakeNoAnimAndWallHackMatrix(
		int awakeKillCount,
		int noVentAnimKillCount,
		bool wallHack,
		bool expectedNoAnim,
		bool expectedWallHack)
	{
		// Arrange
		createInitialized(awakeKillCount, 1, noVentAnimKillCount, wallHack);

		// Act
		bool noAnim = UnderWarper.IsNoAnimateVent;
		bool wallHackFlag = UnderWarper.IsWallHackVent;

		// Assert
		Assert.Equal(expectedNoAnim, noAnim);
		Assert.Equal(expectedWallHack, wallHackFlag);
	}

	[Fact]
	public void StaticVentFlags_WhenLocalRoleIsNotUnderWarper_ReturnFalse()
	{
		// Arrange
		ExtremeRoleManager.GameRole[1] = new YoYo();

		// Act
		bool noAnim = UnderWarper.IsNoAnimateVent;
		bool wallHack = UnderWarper.IsWallHackVent;

		// Assert
		Assert.False(noAnim);
		Assert.False(wallHack);
	}

	[Fact]
	public void UseVentWithNoAnimation_WhenVentOrPlayerMissing_LeavesPlayerStateUnchanged()
	{
		// Arrange
		Mock<ShipStatus> ship = new(IntPtr.Zero);
		ship.SetupGet(s => s.AllVents).Returns(new Il2CppReferenceArray<Vent>(0));
		this.context.SetShipStatus(ship.Object);
		this.context.LocalPlayerMock.SetupProperty(p => p.inVent, false);
		this.rpcCommands.Clear();

		// Act
		UnderWarper.UseVentWithNoAnimation(99, 1, true);
		UnderWarper.UseVentWithNoAnimation(1, 1, false);

		// Assert
		Assert.False(this.context.LocalPlayerMock.Object.inVent);
		Assert.Empty(this.rpcCommands);
	}

	[Fact]
	public void RpcUseVentWithNoAnimation_Enter_UpdatesPlayerStateAndSendsRpcPayload()
	{
		// Arrange
		Mock<PlayerControl> p2 = setupVentAndRemotePlayer(2, 7);
		var prevActionHelper = Il2CppSystem.MockActionop_ImplicitHelper<RoleEffectAnimation>.Instance;
		Mock<Il2CppSystem.MockActionop_ImplicitHelper<RoleEffectAnimation>> actionHelper = new();
		actionHelper.Setup(h => h.Invoke(It.IsAny<Action<RoleEffectAnimation>>()))
			.Returns((Action<RoleEffectAnimation> _) => null!);
		Il2CppSystem.MockActionop_ImplicitHelper<RoleEffectAnimation>.Instance = actionHelper.Object;
		this.rpcCommands.Clear();
		this.rpcBytes.Clear();
		this.rpcPackedInts.Clear();
		this.rpcBools.Clear();
		this.context.ResetRpcBuffers();
		try
		{
			// Act
			UnderWarper.RpcUseVentWithNoAnimation(p2.Object, 7, true);

			// Assert
			Assert.True(p2.Object.inVent);
			Assert.False(p2.Object.Visible);
			Assert.False(p2.Object.moveable);
			Assert.Equal([(byte)RPCOperator.Command.UnderWarperUseVentWithNoAnime], this.rpcCommands);
			Assert.Equal([(byte)2], this.rpcBytes);
			Assert.Equal([7], this.rpcPackedInts);
			Assert.Equal([true], this.rpcBools);
		}
		finally
		{
			Il2CppSystem.MockActionop_ImplicitHelper<RoleEffectAnimation>.Instance = prevActionHelper!;
		}
	}

	[Fact]
	public void UseVentWithNoAnimation_Exit_RestoresPlayerState()
	{
		// Arrange
		Mock<PlayerControl> p2 = setupVentAndRemotePlayer(2, 7);
		var prevActionHelper = Il2CppSystem.MockActionop_ImplicitHelper<RoleEffectAnimation>.Instance;
		Mock<Il2CppSystem.MockActionop_ImplicitHelper<RoleEffectAnimation>> actionHelper = new();
		actionHelper.Setup(h => h.Invoke(It.IsAny<Action<RoleEffectAnimation>>()))
			.Returns((Action<RoleEffectAnimation> _) => null!);
		Il2CppSystem.MockActionop_ImplicitHelper<RoleEffectAnimation>.Instance = actionHelper.Object;
		try
		{
			UnderWarper.UseVentWithNoAnimation(2, 7, true);

			// Act
			UnderWarper.UseVentWithNoAnimation(2, 7, false);

			// Assert
			Assert.False(p2.Object.inVent);
			Assert.True(p2.Object.Visible);
			Assert.True(p2.Object.moveable);
		}
		finally
		{
			Il2CppSystem.MockActionop_ImplicitHelper<RoleEffectAnimation>.Instance = prevActionHelper!;
		}
	}

	private Mock<PlayerControl> setupVentAndRemotePlayer(byte playerId, int ventId)
	{
		Mock<Vent> vent = new(IntPtr.Zero);
		vent.SetupGet(v => v.Id).Returns(ventId);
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

		var (p2, _) = RoleTestContext.CreatePlayerMock(playerId, "UW", Vector3.zero, false, false);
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
		return p2;
	}

	private UnderWarper createInitialized(int awakeKillCount, int ventLinkKillCount, int noVentAnimKillCount, bool wallHack)
	{
		UnderWarper role = new();
		role.CreateRoleAllOption();
		this.context.SetOptionSelection(role.Loader, UnderWarper.UnderWarperOption.AwakeKillCount, awakeKillCount);
		this.context.SetOptionSelection(role.Loader, UnderWarper.UnderWarperOption.VentLinkKillCout, ventLinkKillCount);
		this.context.SetOptionSelection(role.Loader, UnderWarper.UnderWarperOption.NoVentAnimeKillCout, noVentAnimKillCount);
		this.context.SetOptionSelection(role.Loader, UnderWarper.UnderWarperOption.WallHackVent, wallHack ? 1 : 0);
		role.Initialize();
		ExtremeRoleManager.GameRole[1] = role;
		return role;
	}
}
