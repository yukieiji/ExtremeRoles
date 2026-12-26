using System;
using System.Reflection;

using Hazel;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using MonoMod.RuntimeDetour;
using Moq;
using UnityEngine;
using Xunit;

using ExtremeRoles.Module.CustomOption;
using ExtremeRoles.Module.SystemType;
using ExtremeRoles.Roles;
using ExtremeRoles.Roles.Solo.Impostor;

#nullable enable

namespace ExtremeRoles.UnitTest.Roles.Solo.Impostor;

[Collection(nameof(MockSetupHelper.SetupUnityCommonMocks))]
public sealed class ZombieTests : IDisposable
{
	private delegate Vector3 BoundsCenterOrig(ref Bounds self);
	private delegate Vector3 BoundsCenterHook(BoundsCenterOrig orig, ref Bounds self);

	private readonly RoleTestContext context;
	private readonly MockExtensionsToTextColorHelper? previousTextColor;
	private readonly MockLayerMaskop_ImplicitHelper2? previousLayerMask;
	private Hook? boundsHook;

	public ZombieTests()
	{
		this.previousTextColor = MockExtensionsToTextColorHelper.Instance;
		this.previousLayerMask = MockLayerMaskop_ImplicitHelper2.Instance;
		this.context = new RoleTestContext();
		try
		{
			this.context.SetLobbyMode(false);
			this.context.AddCachedRoleSpriteBundle(ExtremeRoleId.Zombie);
			this.context.SetupArrowTemplate();
			this.context.SetProgressState(GameProgressSystem.Progress.Task);

			Mock<GameObject> chatGo = new(IntPtr.Zero);
			chatGo.Setup(g => g.SetActive(It.IsAny<bool>()));
			Mock<ChatController> chat = new(IntPtr.Zero);
			chat.SetupGet(c => c.gameObject).Returns(chatGo.Object);
			this.context.HudMock.SetupGet(h => h.Chat).Returns(chat.Object);

			Mock<MockExtensionsToTextColorHelper> textColor = new();
			textColor.Setup(h => h.Invoke(It.IsAny<Color>())).Returns("<color=#FF0000>");
			MockExtensionsToTextColorHelper.Instance = textColor.Object;

			Mock<MockLayerMaskop_ImplicitHelper2> layerMaskHelper = new();
			layerMaskHelper.Setup(h => h.Invoke(It.IsAny<int>())).Returns(default(LayerMask));
			MockLayerMaskop_ImplicitHelper2.Instance = layerMaskHelper.Object;

			MethodInfo boundsCenterGetter = typeof(Bounds).GetProperty(nameof(Bounds.center))!.GetGetMethod()!;
			this.boundsHook = new Hook(
				boundsCenterGetter,
				new BoundsCenterHook((BoundsCenterOrig _, ref Bounds _) => Vector3.zero));
		}
		catch
		{
			Dispose();
			throw;
		}
	}

	public void Dispose()
	{
		try
		{
			this.boundsHook?.Dispose();
			this.boundsHook = null;
		}
		finally
		{
			MockLayerMaskop_ImplicitHelper2.Instance = this.previousLayerMask!;
			MockExtensionsToTextColorHelper.Instance = this.previousTextColor!;
			this.context.Dispose();
		}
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
	public void TryRolePlayerKillTo_WhenKillCountMeetsAwake_AwakesRole()
	{
		// Arrange
		Zombie role = createInitializedZombie(awakeKillCount: 1, resurrectKillCount: 2, canResurrectOnExil: false);
		var (victimMock, _) = RoleTestContext.CreatePlayerMock(2, "Victim", Vector3.zero, false, false);
		Assert.False(role.IsAwake);

		// Act
		role.TryRolePlayerKillTo(this.context.LocalPlayerMock.Object, victimMock.Object);

		// Assert
		Assert.True(role.IsAwake);
	}

	[Fact]
	public void RpcAbility_UseResurrect_MarksResurrectedAndStopsBlockingMeetingInfo()
	{
		// Arrange
		Zombie role = createInitializedZombie(awakeKillCount: 0, resurrectKillCount: 1, canResurrectOnExil: false);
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
		Assert.False(role.IsBlockShowPlayingRoleInfo());
	}

	[Fact]
	public void RpcAbility_UseResurrectWithMissingRole_DoesNotModifyExistingRole()
	{
		// Arrange
		Zombie role = createInitializedZombie(awakeKillCount: 0, resurrectKillCount: 1, canResurrectOnExil: false);
		ExtremeRoleManager.GameRole[1] = role;
		FieldInfo isResurrectedField = typeof(Zombie).GetField("isResurrected", BindingFlags.NonPublic | BindingFlags.Instance)!;
		Mock<MessageReader> readerMock = new();
		readerMock.SetupSequence(r => r.ReadByte())
			.Returns((byte)Zombie.ZombieRpcOps.UseResurrect)
			.Returns((byte)99);
		MessageReader reader = readerMock.Object;

		// Act
		Zombie.RpcAbility(ref reader);

		// Assert
		Assert.False((bool)isResurrectedField.GetValue(role)!);
	}

	[Fact]
	public void GetDisplayInfo_WhenAsleep_ReturnsImpostorDisguise()
	{
		// Arrange
		Zombie role = createInitializedZombie(awakeKillCount: 1, resurrectKillCount: 2, canResurrectOnExil: false);

		// Act
		string name = role.GetColoredRoleName(false);
		Color color = role.GetNameColor(false);
		string desc = role.GetFullDescription();
		string important = role.GetImportantText();
		string intro = role.GetIntroDescription();
		string fakeOpt = role.GetFakeOptionString();

		// Assert
		Assert.Contains("Impostor", name);
		Assert.Equal(Palette.ImpostorRed, color);
		Assert.NotEmpty(desc);
		Assert.NotEmpty(important);
		Assert.NotEmpty(intro);
		Assert.Equal(string.Empty, fakeOpt);
	}

	[Fact]
	public void GetDisplayInfo_WhenAwake_ReturnsZombieInfo()
	{
		// Arrange
		Zombie role = createInitializedZombie(awakeKillCount: 0, resurrectKillCount: 2, canResurrectOnExil: false);

		// Act
		string truthName = role.GetColoredRoleName(true);
		string desc = role.GetFullDescription();
		string important = role.GetImportantText();
		string intro = role.GetIntroDescription();
		Color awakeColor = role.GetNameColor(false);
		Color truthColor = role.GetNameColor(true);

		// Assert
		Assert.Contains("Zombie", truthName);
		Assert.Contains("Zombie", desc);
		Assert.NotEmpty(important);
		Assert.NotEmpty(intro);
		Assert.Equal(truthColor, awakeColor);
	}

	[Fact]
	public void IsActivate_WhenPlayerStaysAtOrigin_ReturnsTrue()
	{
		// Arrange
		Zombie role = createInitializedZombie(awakeKillCount: 0, resurrectKillCount: 1, canResurrectOnExil: false);

		// Act
		bool isActivate = role.IsActivate();

		// Assert
		Assert.True(isActivate);
	}

	[Fact]
	public void IsAbilityUse_AndUseAbility_WhenOutsideRoom_ReturnFalse()
	{
		// Arrange
		setupRoomWithOverlap(hitPlayer: false);
		Zombie role = createInitializedZombie(awakeKillCount: 0, resurrectKillCount: 1, canResurrectOnExil: false);
		role.CreateAbility();

		// Act
		bool canUse = role.IsAbilityUse();
		bool used = role.UseAbility();

		// Assert
		Assert.NotNull(role.Button);
		Assert.False(canUse);
		Assert.False(used);
	}

	[Fact]
	public void IsAbilityUse_WhenInsideTargetRoom_ReturnsTrue()
	{
		// Arrange
		setupRoomWithOverlap(hitPlayer: true);
		Zombie role = createInitializedZombie(awakeKillCount: 0, resurrectKillCount: 1, canResurrectOnExil: false);
		role.CreateAbility();

		// Act
		bool canUse = role.IsAbilityUse();

		// Assert
		Assert.True(canUse);
	}

	[Fact]
	public void UseAbility_WhenInsideTargetRoom_ReturnsTrue()
	{
		// Arrange
		setupRoomWithOverlap(hitPlayer: true);
		Zombie role = createInitializedZombie(awakeKillCount: 0, resurrectKillCount: 1, canResurrectOnExil: false);
		role.CreateAbility();

		// Act
		bool used = role.UseAbility();

		// Assert
		Assert.True(used);
	}

	[Fact]
	public void ExiledAction_WhenCanResurrectOnExilFalse_DoesNotStartReviver()
	{
		// Arrange
		Zombie role = createInitializedZombie(awakeKillCount: 0, resurrectKillCount: 1, canResurrectOnExil: false);
		FieldInfo canResField = typeof(Zombie).GetField("canResurrect", BindingFlags.NonPublic | BindingFlags.Instance)!;
		canResField.SetValue(role, true);

		// Act
		role.ExiledAction(this.context.LocalPlayerMock.Object);

		// Assert
		Assert.False(role.IsBlockShowMeetingRoleInfo());
		Assert.False(role.IsBlockShowPlayingRoleInfo());
	}

	[Fact]
	public void ExiledAction_WhenCanResurrectOnExilTrue_StartsReviverAndBlocksMeetingInfo()
	{
		// Arrange
		Zombie role = createInitializedZombie(awakeKillCount: 0, resurrectKillCount: 1, canResurrectOnExil: true);
		FieldInfo canResField = typeof(Zombie).GetField("canResurrect", BindingFlags.NonPublic | BindingFlags.Instance)!;
		canResField.SetValue(role, true);

		// Act
		role.ExiledAction(this.context.LocalPlayerMock.Object);

		// Assert
		Assert.True(role.IsBlockShowMeetingRoleInfo());
		Assert.True(role.IsBlockShowPlayingRoleInfo());
	}

	[Fact]
	public void RolePlayerKilledAction_WhenCanResurrectTrue_StartsReviverAndBlocksMeetingInfo()
	{
		// Arrange
		Zombie role = createInitializedZombie(awakeKillCount: 0, resurrectKillCount: 1, canResurrectOnExil: false);
		FieldInfo canResField = typeof(Zombie).GetField("canResurrect", BindingFlags.NonPublic | BindingFlags.Instance)!;
		canResField.SetValue(role, true);
		var (killer, _) = RoleTestContext.CreatePlayerMock(2, "Killer", Vector3.zero, false, false);

		// Act
		role.RolePlayerKilledAction(this.context.LocalPlayerMock.Object, killer.Object);

		// Assert
		Assert.True(role.IsBlockShowMeetingRoleInfo());
		Assert.True(role.IsBlockShowPlayingRoleInfo());
	}

	private void setupRoomWithOverlap(bool hitPlayer)
	{
		Mock<Collider2D> localCol = new(IntPtr.Zero);
		this.context.LocalPlayerMock.Setup(p => p.GetComponent<Collider2D>()).Returns(localCol.Object);

		Mock<Collider2D> roomArea = new(IntPtr.Zero);
		roomArea
			.Setup(a => a.OverlapCollider(It.IsAny<ContactFilter2D>(), It.IsAny<Il2CppReferenceArray<Collider2D>>()))
			.Returns((ContactFilter2D _, Il2CppReferenceArray<Collider2D> buffer) =>
			{
				if (hitPlayer && buffer != null && buffer.Length > 0)
				{
					buffer[0] = localCol.Object;
					return 1;
				}
				return 0;
			});

		Mock<PlainShipRoom> room = new(IntPtr.Zero);
		room.SetupGet(r => r.RoomId).Returns(SystemTypes.Cafeteria);
		room.SetupGet(r => r.roomArea).Returns(roomArea.Object);

		Mock<ShipStatus> ship = new(IntPtr.Zero);
		ship.SetupGet(s => s.AllRooms).Returns(new Il2CppReferenceArray<PlainShipRoom>([room.Object]));
		this.context.SetShipStatus(ship.Object);
	}

	private Zombie createInitializedZombie(int awakeKillCount, int resurrectKillCount, bool canResurrectOnExil)
	{
		Zombie role = new();
		role.CreateRoleAllOption();
		this.context.SetOptionSelection(role.Loader, Zombie.ZombieOption.AwakeKillCount, awakeKillCount);
		this.context.SetOptionSelection(role.Loader, Zombie.ZombieOption.ResurrectKillCount, resurrectKillCount);
		this.context.SetOptionSelection(role.Loader, Zombie.ZombieOption.CanResurrectOnExil, canResurrectOnExil ? 1 : 0);
		role.Initialize();
		return role;
	}
}
