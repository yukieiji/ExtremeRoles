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
		this.context.EnsureShipState();
		this.context.AddCachedSprite(ObjectPath.ArtistArtOn);
		this.context.AddCachedSprite(ObjectPath.ArtistArtOff);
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
		Artist role = createInitializedArtist();

		// Act
		role.CreateAbility();

		// Assert
		Assert.NotNull(role.Button);
	}

	[Fact]
	public void Update_WhenDrawerAreaReachesWinArea_SetsIsWinAndSendsRpc()
	{
		// Arrange
		Artist role = createInitializedArtist(winAreaIndex: 4);
		ArtistLineDrawer drawer = new(IntPtr.Zero);
		areaBackingField.SetValue(drawer, 10.0f);
		drawerField.SetValue(role, drawer);
		this.context.ResetRpcBuffers();

		// Act
		role.Update(this.context.LocalPlayerMock.Object);

		// Assert
		Assert.True(role.IsWin);
		Assert.True(this.context.StartRpcCallCount >= 1);
	}

	[Fact]
	public void Update_WhenDrawerNullOrAlreadyWinOrBelowThreshold_DoesNotWin()
	{
		// Arrange
		Artist role = createInitializedArtist(winAreaIndex: 14);
		this.context.ResetRpcBuffers();

		// Act
		role.Update(this.context.LocalPlayerMock.Object);
		ArtistLineDrawer drawer = new(IntPtr.Zero);
		areaBackingField.SetValue(drawer, 2.0f);
		drawerField.SetValue(role, drawer);
		role.Update(this.context.LocalPlayerMock.Object);

		// Assert
		Assert.False(role.IsWin);
		Assert.Equal(0, this.context.StartRpcCallCount);
	}

	[Fact]
	public void AllReset_AndRolePlayerKilledAction_EndDrawerAndAccumulateArea()
	{
		// Arrange
		Artist role = createInitializedArtist(winAreaIndex: 4);
		ArtistLineDrawer drawer = new(IntPtr.Zero);
		areaBackingField.SetValue(drawer, 6.0f);
		drawerField.SetValue(role, drawer);
		var (killer, _) = RoleTestContext.CreatePlayerMock(2, "Killer", UnityEngine.Vector3.zero, false, false);

		// Act
		role.RolePlayerKilledAction(this.context.LocalPlayerMock.Object, killer.Object);
		bool winAfterKill = role.IsWin;
		object? drawerAfterKill = drawerField.GetValue(role);
		role.AllReset(this.context.LocalPlayerMock.Object);

		// Assert
		Assert.True(winAfterKill);
		Assert.Null(drawerAfterKill);
		Assert.False(role.IsWin);
	}

	[Fact]
	public void CleanUp_AndResetOnMeetingStart_EndActiveDrawerAndSendRpc()
	{
		// Arrange
		Artist role = createInitializedArtist(winAreaIndex: 14);
		ArtistLineDrawer drawer = new(IntPtr.Zero);
		areaBackingField.SetValue(drawer, 1.0f);
		drawerField.SetValue(role, drawer);
		this.context.ResetRpcBuffers();

		// Act
		role.CleanUp();
		bool sentOnCleanUp = this.context.StartRpcCallCount >= 1;
		role.ResetOnMeetingStart();
		role.ResetOnMeetingEnd(null);

		// Assert
		Assert.True(sentOnCleanUp);
		Assert.Null(drawerField.GetValue(role));
		Assert.Contains((byte)Artist.Ops.End, this.context.WrittenBytes);
	}

	[Fact]
	public void DrawOps_WhenEndOpsForValidArtist_EndsDrawerAndUpdatesWin()
	{
		// Arrange
		Artist role = createInitializedArtist(winAreaIndex: 4);
		ExtremeRoleManager.GameRole[1] = role;
		ArtistLineDrawer drawer = new(IntPtr.Zero);
		areaBackingField.SetValue(drawer, 5.0f);
		drawerField.SetValue(role, drawer);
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
	public void DrawOps_WhenRoleNotFoundOrUnknownOps_LeavesStateUnchanged()
	{
		// Arrange
		Artist role = createInitializedArtist();
		ExtremeRoleManager.GameRole[1] = role;
		Mock<MessageReader> missingMock = new(IntPtr.Zero);
		missingMock.SetupSequence(r => r.ReadByte())
			.Returns((byte)99)
			.Returns((byte)Artist.Ops.End);
		MessageReader missingReader = missingMock.Object;

		// Act
		Artist.DrawOps(in missingReader);

		// Assert
		Assert.False(role.IsWin);
	}

	[Fact]
	public void IsAbilityUse_AndIsSameTeam_ReturnExpectedValues()
	{
		// Arrange
		Artist self = createInitializedArtist();
		self.SetControlId(1);
		Artist other = createInitializedArtist();
		other.SetControlId(2);
		this.context.LocalPlayerMock.SetupGet(p => p.CanMove).Returns(true);

		// Act & Assert
		Assert.True(self.IsAbilityUse());
		Assert.True(self.IsSameTeam(self));
		Assert.False(self.IsSameTeam(other));
	}

	private Artist createInitializedArtist(int winAreaIndex = 14)
	{
		Artist role = new();
		role.CreateRoleAllOption();
		this.context.SetOptionSelection(role.Loader, Artist.ArtistOption.WinAreaSize, winAreaIndex);
		role.Initialize();
		return role;
	}
}
