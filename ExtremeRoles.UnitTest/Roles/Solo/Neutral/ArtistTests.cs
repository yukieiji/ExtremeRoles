using System;
using System.Reflection;

using Hazel;
using Moq;
using Xunit;

using ExtremeRoles.Module.CustomMonoBehaviour;
using ExtremeRoles.Module.CustomOption;
using ExtremeRoles.Resources;
using ExtremeRoles.Roles;
using ExtremeRoles.Roles.API.Interface;
using ExtremeRoles.Roles.Solo.Neutral;

#nullable enable

namespace ExtremeRoles.UnitTest.Roles.Solo.Neutral;

[Collection(nameof(MockSetupHelper.SetupUnityCommonMocks))]
public sealed class ArtistTests : IDisposable
{
	private static readonly FieldInfo drawerField = typeof(Artist)
		.GetField("drawer", BindingFlags.NonPublic | BindingFlags.Instance)!;

	private static readonly FieldInfo areaBackingField = typeof(ArtistLineDrawer)
		.GetField("<Area>k__BackingField", BindingFlags.NonPublic | BindingFlags.Instance)!;

	private readonly RoleTestContext context;

	public ArtistTests()
	{
		this.context = new RoleTestContext();
		try
		{
			this.context.EnsureShipState();
			this.context.AddCachedSprite(ObjectPath.ArtistArtOn);
			this.context.AddCachedSprite(ObjectPath.ArtistArtOff);
		}
		catch
		{
			this.context.Dispose();
			throw;
		}
	}

	public void Dispose()
	{
		this.context.Dispose();
	}

	[Fact]
	public void CreateRoleAllOption_CreatesExpectedDefaultOptions()
	{
		// Arrange
		int groupId = ExtremeRoleManager.GetRoleGroupId(ExtremeRoleId.Artist);
		Artist role = new();

		// Act
		role.CreateRoleAllOption();

		// Assert
		bool exists = OptionManager.Instance.TryGetCategory(OptionTab.NeutralTab, groupId, out var category);
		Assert.True(exists);
		Assert.NotNull(category);
		Assert.False(role.Loader.GetValue<Artist.ArtistOption, bool>(Artist.ArtistOption.CanUseVent));
		Assert.Equal(15, role.Loader.GetValue<Artist.ArtistOption, int>(Artist.ArtistOption.WinAreaSize));
		Assert.Equal(3.0f, role.Loader.GetValue<RoleAbilityCommonOption, float>(RoleAbilityCommonOption.AbilityActiveTime), 1);
	}

	[Fact]
	public void CreateAbility_CreatesPassiveAbilityButton()
	{
		// Arrange
		Artist role = createInitializedArtist(14);

		// Act
		role.CreateAbility();

		// Assert
		Assert.NotNull(role.Button);
	}

	[Fact]
	public void Update_WhenDrawerAreaReachesWinArea_SetsIsWinAndSendsRpc()
	{
		// Arrange
		Artist role = createInitializedArtist(4);
		attachDrawer(role, 10.0f);
		this.context.ResetRpcBuffers();

		// Act
		role.Update(this.context.LocalPlayerMock.Object);

		// Assert
		Assert.True(role.IsWin);
		Assert.Equal(1, this.context.StartRpcCallCount);
	}

	[Fact]
	public void Update_WhenDrawerNull_DoesNotWinAndSendsNoRpc()
	{
		// Arrange
		Artist role = createInitializedArtist(14);
		this.context.ResetRpcBuffers();

		// Act
		role.Update(this.context.LocalPlayerMock.Object);

		// Assert
		Assert.False(role.IsWin);
		Assert.Equal(0, this.context.StartRpcCallCount);
	}

	[Fact]
	public void Update_WhenDrawerAreaBelowThreshold_DoesNotWinAndSendsNoRpc()
	{
		// Arrange
		Artist role = createInitializedArtist(14);
		attachDrawer(role, 2.0f);
		this.context.ResetRpcBuffers();

		// Act
		role.Update(this.context.LocalPlayerMock.Object);

		// Assert
		Assert.False(role.IsWin);
		Assert.Equal(0, this.context.StartRpcCallCount);
	}

	[Fact]
	public void Update_WhenAlreadyWin_DoesNotSendRpcAgain()
	{
		// Arrange
		Artist role = createInitializedArtist(4);
		role.IsWin = true;
		attachDrawer(role, 10.0f);
		this.context.ResetRpcBuffers();

		// Act
		role.Update(this.context.LocalPlayerMock.Object);

		// Assert
		Assert.True(role.IsWin);
		Assert.Equal(0, this.context.StartRpcCallCount);
	}

	[Fact]
	public void RolePlayerKilledAction_EndsDrawerAndAccumulatesArea()
	{
		// Arrange
		Artist role = createInitializedArtist(4);
		attachDrawer(role, 6.0f);
		var (killer, _) = RoleTestContext.CreatePlayerMock(2, "Killer", UnityEngine.Vector3.zero, false, false);

		// Act
		role.RolePlayerKilledAction(this.context.LocalPlayerMock.Object, killer.Object);

		// Assert
		Assert.True(role.IsWin);
		Assert.Null(drawerField.GetValue(role));
	}

	[Fact]
	public void AllReset_EndsDrawerAndClearsWinState()
	{
		// Arrange
		Artist role = createInitializedArtist(4);
		role.IsWin = true;
		attachDrawer(role, 6.0f);

		// Act
		role.AllReset(this.context.LocalPlayerMock.Object);

		// Assert
		Assert.False(role.IsWin);
		Assert.Null(drawerField.GetValue(role));
	}

	[Fact]
	public void ResetOnMeetingStart_WhenDrawerActive_EndsDrawerAndSendsEndRpc()
	{
		// Arrange
		Artist role = createInitializedArtist(14);
		attachDrawer(role, 1.0f);
		this.context.ResetRpcBuffers();

		// Act
		role.ResetOnMeetingStart();

		// Assert
		Assert.Null(drawerField.GetValue(role));
		Assert.Equal(1, this.context.StartRpcCallCount);
		Assert.Equal((byte)1, this.context.WrittenBytes[0]);
		Assert.Equal((byte)Artist.Ops.End, this.context.WrittenBytes[1]);
		this.context.ClientMock.Verify(
			c => c.StartRpcImmediately(
				It.IsAny<uint>(),
				(byte)RPCOperator.Command.ArtistRpcOps,
				It.IsAny<SendOption>(),
				It.IsAny<int>()),
			Times.Once);
	}

	[Fact]
	public void CleanUp_WhenDrawerActive_EndsDrawerAndSendsEndRpc()
	{
		// Arrange
		Artist role = createInitializedArtist(14);
		attachDrawer(role, 1.0f);
		this.context.ResetRpcBuffers();

		// Act
		role.CleanUp();

		// Assert
		Assert.Null(drawerField.GetValue(role));
		Assert.Equal(1, this.context.StartRpcCallCount);
		Assert.Equal((byte)1, this.context.WrittenBytes[0]);
		Assert.Equal((byte)Artist.Ops.End, this.context.WrittenBytes[1]);
		this.context.ClientMock.Verify(
			c => c.StartRpcImmediately(
				It.IsAny<uint>(),
				(byte)RPCOperator.Command.ArtistRpcOps,
				It.IsAny<SendOption>(),
				It.IsAny<int>()),
			Times.Once);
	}

	[Fact]
	public void DrawOps_WhenEndOpsForValidArtist_EndsDrawerAndUpdatesWin()
	{
		// Arrange
		Artist role = createInitializedArtist(4);
		ExtremeRoleManager.GameRole[1] = role;
		attachDrawer(role, 5.0f);
		Mock<MessageReader> readerMock = new(IntPtr.Zero);
		readerMock.SetupSequence(r => r.ReadByte())
			.Returns((byte)1)
			.Returns((byte)Artist.Ops.End);
		MessageReader reader = readerMock.Object;

		// Act
		Artist.DrawOps(in reader);

		// Assert
		Assert.True(role.IsWin);
		Assert.Null(drawerField.GetValue(role));
	}

	[Fact]
	public void DrawOps_WhenRoleNotFound_LeavesStateUnchanged()
	{
		// Arrange
		Artist role = createInitializedArtist(14);
		ExtremeRoleManager.GameRole[1] = role;
		attachDrawer(role, 1.0f);
		Mock<MessageReader> missingMock = new(IntPtr.Zero);
		missingMock.SetupSequence(r => r.ReadByte())
			.Returns((byte)99)
			.Returns((byte)Artist.Ops.End);
		MessageReader missingReader = missingMock.Object;

		// Act
		Artist.DrawOps(in missingReader);

		// Assert
		Assert.False(role.IsWin);
		Assert.NotNull(drawerField.GetValue(role));
	}

	[Fact]
	public void DrawOps_WhenUnknownOps_LeavesDrawerAndWinUnchanged()
	{
		// Arrange
		Artist role = createInitializedArtist(4);
		ExtremeRoleManager.GameRole[1] = role;
		attachDrawer(role, 5.0f);
		Mock<MessageReader> unknownMock = new(IntPtr.Zero);
		unknownMock.SetupSequence(r => r.ReadByte())
			.Returns((byte)1)
			.Returns((byte)255);
		MessageReader unknownReader = unknownMock.Object;

		// Act
		Artist.DrawOps(in unknownReader);

		// Assert
		Assert.False(role.IsWin);
		Assert.NotNull(drawerField.GetValue(role));
	}

	[Fact]
	public void IsAbilityUse_WhenCanMove_ReturnsTrue()
	{
		// Arrange
		Artist self = createInitializedArtist(14);
		this.context.LocalPlayerMock.SetupGet(p => p.CanMove).Returns(true);

		// Act
		bool canUse = self.IsAbilityUse();

		// Assert
		Assert.True(canUse);
	}

	[Fact]
	public void IsSameTeam_WhenSameControlId_ReturnsTrue()
	{
		// Arrange
		Artist self = createInitializedArtist(14);
		self.SetControlId(1);

		// Act
		bool same = self.IsSameTeam(self);

		// Assert
		Assert.True(same);
	}

	[Fact]
	public void IsSameTeam_WhenDifferentControlId_ReturnsFalse()
	{
		// Arrange
		Artist self = createInitializedArtist(14);
		self.SetControlId(1);
		Artist other = createInitializedArtist(14);
		other.SetControlId(2);

		// Act
		bool diff = self.IsSameTeam(other);

		// Assert
		Assert.False(diff);
	}

	private static void attachDrawer(Artist role, float area)
	{
		ArtistLineDrawer drawer = new(IntPtr.Zero);
		areaBackingField.SetValue(drawer, area);
		drawerField.SetValue(role, drawer);
	}

	private Artist createInitializedArtist(int winAreaIndex)
	{
		Artist role = new();
		role.CreateRoleAllOption();
		this.context.SetOptionSelection(role.Loader, Artist.ArtistOption.WinAreaSize, winAreaIndex);
		role.Initialize();
		return role;
	}
}
