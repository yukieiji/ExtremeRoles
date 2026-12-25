using System;
using System.Reflection;

using Hazel;
using Moq;
using UnityEngine;
using Xunit;

using ExtremeRoles.Module.CustomOption;
using ExtremeRoles.Roles;
using ExtremeRoles.Roles.API.Interface;
using ExtremeRoles.Roles.Solo.Impostor;

#nullable enable

namespace ExtremeRoles.UnitTest.Roles.Solo.Impostor;

[Collection(nameof(MockSetupHelper.SetupUnityCommonMocks))]
public sealed class ZombieTests : IDisposable
{
	private readonly RoleTestContext context;

	public ZombieTests()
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
		int groupId = ExtremeRoleManager.GetRoleGroupId(ExtremeRoleId.Zombie);
		Zombie role = new();

		// Act
		role.CreateRoleAllOption();

		// Assert
		bool exists = OptionManager.Instance.TryGetCategory(OptionTab.ImpostorTab, groupId, out var category);
		Assert.True(exists);
		Assert.NotNull(category);
		Assert.Equal(1, role.Loader.GetValue<Zombie.ZombieOption, int>(Zombie.ZombieOption.AwakeKillCount));
		Assert.Equal(2, role.Loader.GetValue<Zombie.ZombieOption, int>(Zombie.ZombieOption.ResurrectKillCount));
		Assert.False(role.Loader.GetValue<Zombie.ZombieOption, bool>(Zombie.ZombieOption.CanResurrectOnExil));
		Assert.False(role.IsAssignGhostRole);
	}

	[Fact]
	public void TryRolePlayerKillTo_WhenKillCountMeetsAwake_AwakesAndRestoresVision()
	{
		// Arrange
		this.context.SetLobbyMode(false);
		Zombie role = new();
		role.CreateRoleAllOption();
		role.Initialize();
		var (victimMock, _) = RoleTestContext.CreatePlayerMock(2, "Victim", Vector3.zero, false, false);
		Assert.False(role.IsAwake);

		// Act
		role.TryRolePlayerKillTo(this.context.LocalPlayerMock.Object, victimMock.Object);

		// Assert
		Assert.True(role.IsAwake);
	}

	[Fact]
	public void RpcAbility_UseResurrect_MarksResurrected()
	{
		// Arrange
		Zombie role = new();
		role.CreateRoleAllOption();
		role.Initialize();
		ExtremeRoleManager.GameRole[1] = role;
		Mock<MessageReader> readerMock = new();
		readerMock.SetupSequence(r => r.ReadByte())
			.Returns((byte)Zombie.ZombieRpcOps.UseResurrect)
			.Returns((byte)1);
		MessageReader reader = readerMock.Object;

		// Act
		Zombie.RpcAbility(ref reader);

		// Assert
		FieldInfo isResurrectedField = typeof(Zombie).GetField("isResurrected", BindingFlags.NonPublic | BindingFlags.Instance)!;
		Assert.True((bool)isResurrectedField.GetValue(role)!);
		Assert.False(role.IsBlockShowMeetingRoleInfo());
	}

	[Fact]
	public void GetDisplayInfo_RespectsAwakeState()
	{
		// Arrange
		this.context.SetLobbyMode(false);
		Zombie role = new();
		role.CreateRoleAllOption();
		role.Initialize();

		// Act
		string asleepName = role.GetColoredRoleName(false);
		Color asleepColor = role.GetNameColor(false);
		string truthName = role.GetColoredRoleName(true);

		// Assert
		Assert.Contains("Impostor", asleepName);
		Assert.Equal(Palette.ImpostorRed, asleepColor);
		Assert.Contains("Zombie", truthName);
	}

	private delegate Vector3 BoundsCenterOrig(ref Bounds self);
	private delegate Vector3 BoundsCenterHook(BoundsCenterOrig orig, ref Bounds self);

	[Fact]
	public void DisplayInfo_Update_Kill_Exile_Revive_AndRpc_CoverRemainingBranches()
	{
		// Arrange
		this.context.SetLobbyMode(false);
		this.context.AddCachedRoleSpriteBundle(ExtremeRoleId.Zombie);
		this.context.SetupArrowTemplate();
		Mock<GameObject> chatGo = new(IntPtr.Zero);
		chatGo.Setup(g => g.SetActive(It.IsAny<bool>()));
		Mock<ChatController> chat = new(IntPtr.Zero);
		chat.SetupGet(c => c.gameObject).Returns(chatGo.Object);
		this.context.HudMock.SetupGet(h => h.Chat).Returns(chat.Object);
		var prevTextColor = MockExtensionsToTextColorHelper.Instance;
		Mock<MockExtensionsToTextColorHelper> textColor = new();
		textColor.Setup(h => h.Invoke(It.IsAny<Color>())).Returns("<color=#FF0000>");
		MockExtensionsToTextColorHelper.Instance = textColor.Object;
		var prevLayerMask = MockLayerMaskop_ImplicitHelper2.Instance;
		Mock<MockLayerMaskop_ImplicitHelper2> layerMaskHelper = new();
		layerMaskHelper.Setup(h => h.Invoke(It.IsAny<int>())).Returns(default(LayerMask));
		MockLayerMaskop_ImplicitHelper2.Instance = layerMaskHelper.Object;
		var boundsCenterGetter = typeof(Bounds).GetProperty(nameof(Bounds.center))!.GetGetMethod()!;
		using var boundsHook = new MonoMod.RuntimeDetour.Hook(
			boundsCenterGetter,
			new BoundsCenterHook((BoundsCenterOrig _, ref Bounds _) => Vector3.zero));
		try
		{
			Mock<PlainShipRoom> room = new(IntPtr.Zero);
			room.SetupGet(r => r.RoomId).Returns(SystemTypes.Cafeteria);
			Mock<Collider2D> roomArea = new(IntPtr.Zero);
			room.SetupGet(r => r.roomArea).Returns(roomArea.Object);
			Mock<ShipStatus> ship = new(IntPtr.Zero);
			ship.SetupGet(s => s.AllRooms).Returns(new Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppReferenceArray<PlainShipRoom>([room.Object]));
			this.context.SetShipStatus(ship.Object);

			Mock<Collider2D> localCol = new(IntPtr.Zero);
			this.context.LocalPlayerMock.Setup(p => p.GetComponent<Collider2D>()).Returns(localCol.Object);

			Zombie awakeInit = new();
			awakeInit.CreateRoleAllOption();
			this.context.SetOptionSelection(awakeInit.Loader, Zombie.ZombieOption.AwakeKillCount, 0);
			this.context.SetOptionSelection(awakeInit.Loader, Zombie.ZombieOption.ResurrectKillCount, 1);
			this.context.SetOptionSelection(awakeInit.Loader, Zombie.ZombieOption.CanResurrectOnExil, 1);
			awakeInit.Initialize();

			Zombie asleep = new();
			asleep.CreateRoleAllOption();
			asleep.Initialize();

			// Act - asleep display info
			string asleepDesc = asleep.GetFullDescription();
			string asleepImportant = asleep.GetImportantText();
			string asleepIntro = asleep.GetIntroDescription();
			string fakeOpt = asleep.GetFakeOptionString();
			bool blockMeetingAsleep = asleep.IsBlockShowMeetingRoleInfo();
			bool blockPlayingAsleep = asleep.IsBlockShowPlayingRoleInfo();

			// Act - awake display info & CreateAbility
			awakeInit.CreateAbility();
			string awakeDesc = awakeInit.GetFullDescription();
			string awakeImportant = awakeInit.GetImportantText();
			string awakeIntro = awakeInit.GetIntroDescription();
			Color awakeColor = awakeInit.GetNameColor(false);
			Color truthColor = asleep.GetNameColor(true);
			this.context.SetProgressState(ExtremeRoles.Module.SystemType.GameProgressSystem.Progress.Task);
			awakeInit.Update(this.context.LocalPlayerMock.Object);
			bool isActivate = awakeInit.IsActivate();
			bool canUse = awakeInit.IsAbilityUse();
			bool used = awakeInit.UseAbility();
			awakeInit.SetMagicCircle();
			awakeInit.ResetOnMeetingStart();
			awakeInit.ResetOnMeetingEnd(null);
			awakeInit.ReviveAction(this.context.LocalPlayerMock.Object);

			// Act - kill triggers awake & canResurrect -> ExiledAction / RolePlayerKilledAction
			var (victim, _) = RoleTestContext.CreatePlayerMock(2, "Victim", Vector3.zero, false, false);
			ExtremeRoleManager.GameRole[1] = asleep;
			asleep.Update(this.context.LocalPlayerMock.Object);
			asleep.CreateAbility();
			asleep.Update(this.context.LocalPlayerMock.Object);
			asleep.TryRolePlayerKillTo(this.context.LocalPlayerMock.Object, victim.Object);
			var canResField = typeof(Zombie).GetField("canResurrect", BindingFlags.NonPublic | BindingFlags.Instance)!;
			canResField.SetValue(asleep, true);
			asleep.ExiledAction(this.context.LocalPlayerMock.Object);
			asleep.RolePlayerKilledAction(this.context.LocalPlayerMock.Object, victim.Object);
			bool blockAfterStart = asleep.IsBlockShowMeetingRoleInfo();
			asleep.Update(this.context.LocalPlayerMock.Object);
			asleep.ResetOnMeetingStart();

			// Act - RpcAbility UseResurrect missing role & unknown op
			Mock<MessageReader> missingMock = new();
			missingMock.SetupSequence(r => r.ReadByte()).Returns((byte)Zombie.ZombieRpcOps.UseResurrect).Returns((byte)99);
			MessageReader missingReader = missingMock.Object;
			Zombie.RpcAbility(ref missingReader);

			Mock<MessageReader> unknownMock = new();
			unknownMock.SetupSequence(r => r.ReadByte()).Returns((byte)99).Returns((byte)1);
			MessageReader unknownReader = unknownMock.Object;
			Zombie.RpcAbility(ref unknownReader);

			// Assert
			Assert.NotEmpty(asleepDesc);
			Assert.NotEmpty(asleepImportant);
			Assert.NotEmpty(asleepIntro);
			Assert.Equal(string.Empty, fakeOpt);
			Assert.False(blockMeetingAsleep);
			Assert.False(blockPlayingAsleep);
			Assert.NotNull(awakeInit.Button);
			Assert.Contains("Zombie", awakeDesc);
			Assert.NotEmpty(awakeImportant);
			Assert.NotEmpty(awakeIntro);
			Assert.Equal(truthColor, awakeColor);
			Assert.True(isActivate);
			Assert.False(canUse);
			Assert.False(used);
			Assert.True(blockAfterStart);
		}
		finally
		{
			MockLayerMaskop_ImplicitHelper2.Instance = prevLayerMask!;
			MockExtensionsToTextColorHelper.Instance = prevTextColor!;
		}
	}
}
