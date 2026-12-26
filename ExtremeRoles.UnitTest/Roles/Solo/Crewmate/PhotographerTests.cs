using System;
using System.Collections.Generic;
using System.Reflection;

using AmongUs.GameOptions;
using Hazel;
using MonoMod.RuntimeDetour;
using Moq;
using UnityEngine;
using Xunit;

using ExtremeRoles.Helper;
using ExtremeRoles.Module;
using ExtremeRoles.Module.Ability.Behavior;
using ExtremeRoles.Module.CustomOption;
using ExtremeRoles.Module.Interface;
using ExtremeRoles.Resources;
using ExtremeRoles.Roles;
using ExtremeRoles.Roles.API;
using ExtremeRoles.Roles.API.Interface;
using ExtremeRoles.Roles.Solo.Crewmate;

#nullable enable

namespace ExtremeRoles.UnitTest.Roles.Solo.Crewmate;

[Collection(nameof(MockSetupHelper.SetupUnityCommonMocks))]
public sealed class PhotographerTests : IDisposable
{
	private delegate bool TryGetPlayerRoomOrig(PlayerControl player, out SystemTypes? roomId);
	private delegate bool TryGetPlayerRoomHook(TryGetPlayerRoomOrig orig, PlayerControl player, out SystemTypes? roomId);

	private static readonly FieldInfo chatReportField = typeof(MeetingReporter)
		.GetField("chatReport", BindingFlags.NonPublic | BindingFlags.Instance)!;

	private static readonly MethodInfo tryGetPlayerRoomMethod = typeof(Player)
		.GetMethod(nameof(Player.TryGetPlayerRoom), BindingFlags.Public | BindingFlags.Static)!;

	private readonly RoleTestContext context;
	private readonly Mock<SpriteRenderer> fullScreenMock;

	public PhotographerTests()
	{
		this.context = new RoleTestContext();
		try
		{
			this.context.AddCachedSprite(ObjectPath.PhotographerPhotoCamera);

			Mock<GameObject> fullScreenGameObject = new(IntPtr.Zero);
			fullScreenGameObject.Setup(g => g.SetActive(It.IsAny<bool>()));
			Mock<Transform> fullScreenTransform = new(IntPtr.Zero);
			fullScreenTransform.SetupProperty(t => t.localPosition);

			this.fullScreenMock = new Mock<SpriteRenderer>(IntPtr.Zero);
			this.fullScreenMock.SetupGet(s => s.gameObject).Returns(fullScreenGameObject.Object);
			this.fullScreenMock.SetupGet(s => s.transform).Returns(fullScreenTransform.Object);
			this.fullScreenMock.SetupProperty(s => s.enabled);
			this.fullScreenMock.SetupProperty(s => s.color);

			this.context.HudMock.SetupGet(h => h.FullScreen).Returns(this.fullScreenMock.Object);
			this.context.HudMock.Setup(h => h.StartCoroutine(It.IsAny<Il2CppSystem.Collections.IEnumerator>()));

			MeetingReporter.Reset();
		}
		catch
		{
			Dispose();
			throw;
		}
	}

	public void Dispose()
	{
		MeetingReporter.Reset();
		this.context.Dispose();
	}

	[Fact]
	public void CreateRoleAllOption_CreatesExpectedDefaultOptions()
	{
		// Arrange
		int groupId = ExtremeRoleManager.GetRoleGroupId(ExtremeRoleId.Photographer);
		Photographer role = new();

		// Act
		role.CreateRoleAllOption();

		// Assert
		bool exists = OptionManager.Instance.TryGetCategory(OptionTab.CrewmateTab, groupId, out var category);
		Assert.True(exists);
		Assert.NotNull(category);
		Assert.Equal(30, role.Loader.GetValue<Photographer.PhotographerOption, int>(Photographer.PhotographerOption.AwakeTaskGage));
		Assert.Equal(60, role.Loader.GetValue<Photographer.PhotographerOption, int>(Photographer.PhotographerOption.UpgradePhotoTaskGage));
		Assert.False(role.Loader.GetValue<Photographer.PhotographerOption, bool>(Photographer.PhotographerOption.EnableAllSendChat));
		Assert.Equal(80, role.Loader.GetValue<Photographer.PhotographerOption, int>(Photographer.PhotographerOption.UpgradeAllSendChatTaskGage));
		Assert.Equal(10.0f, role.Loader.GetValue<Photographer.PhotographerOption, float>(Photographer.PhotographerOption.PhotoRange));
		Assert.Equal(5, role.Loader.GetValue<RoleAbilityCommonOption, int>(RoleAbilityCommonOption.AbilityCount));
	}

	[Fact]
	public void RoleSpecificInit_WhenAwakeTaskGageIsZero_AwakesAndKeepsOtherVision()
	{
		// Arrange
		this.context.SetLobbyMode(false);
		Photographer role = createInitializedPhotographer(0, 6, false, 8, true);

		// Act
		bool isAwake = role.IsAwake;

		// Assert
		Assert.True(isAwake);
		Assert.True(role.HasOtherVision);
	}

	[Fact]
	public void RoleSpecificInit_WhenAwakeTaskGageIsPositive_StaysAsleepAndDisablesOtherVision()
	{
		// Arrange
		this.context.SetLobbyMode(false);
		Photographer role = createInitializedPhotographer(3, 6, false, 8, true);

		// Act
		bool isAwake = role.IsAwake;

		// Assert
		Assert.False(isAwake);
		Assert.False(role.HasOtherVision);
	}

	[Theory]
	[InlineData(true, true)]
	[InlineData(true, false)]
	[InlineData(false, true)]
	public void GetColoredRoleName_WhenAwakeOrTruthColor_ReturnsPhotographerName(bool isTruthColor, bool isLobby)
	{
		// Arrange
		this.context.SetLobbyMode(isLobby);
		Photographer role = createInitializedPhotographer(3, 6, false, 8, false);

		// Act
		string roleName = role.GetColoredRoleName(isTruthColor);

		// Assert
		Assert.Contains("Photographer", roleName);
		Assert.DoesNotContain("Crewmate", roleName);
	}

	[Fact]
	public void GetColoredRoleName_WhenNotAwakeAndNotTruthColor_ReturnsCrewmateName()
	{
		// Arrange
		this.context.SetLobbyMode(false);
		Photographer role = createInitializedPhotographer(3, 6, false, 8, false);

		// Act
		string roleName = role.GetColoredRoleName(false);

		// Assert
		Assert.Contains("Crewmate", roleName);
		Assert.DoesNotContain("Photographer", roleName);
	}

	[Fact]
	public void GetFullDescription_WhenNotAwake_ReturnsCrewmateFullDescription()
	{
		// Arrange
		this.context.SetLobbyMode(false);
		Photographer role = createInitializedPhotographer(3, 6, false, 8, false);

		// Act
		string asleepDesc = role.GetFullDescription();

		// Assert
		Assert.Equal("CrewmateFullDescription", asleepDesc);
	}

	[Fact]
	public void GetFullDescription_WhenAwake_ReturnsPhotographerFullDescription()
	{
		// Arrange
		this.context.SetLobbyMode(true);
		Photographer role = createInitializedPhotographer(3, 6, false, 8, false);

		// Act
		string awakeDesc = role.GetFullDescription();

		// Assert
		Assert.Equal("PhotographerFullDescription", awakeDesc);
	}

	[Fact]
	public void GetImportantText_WhenNotAwake_ReturnsCrewmateImportantText()
	{
		// Arrange
		this.context.SetLobbyMode(false);
		Photographer role = createInitializedPhotographer(3, 6, false, 8, false);

		// Act
		string text = role.GetImportantText(true);

		// Assert
		Assert.Contains("Crewmate", text);
		Assert.Contains("crewImportantText", text);
	}

	[Fact]
	public void GetImportantText_WhenAwake_ReturnsPhotographerImportantText()
	{
		// Arrange
		this.context.SetLobbyMode(true);
		Photographer role = createInitializedPhotographer(3, 6, false, 8, false);

		// Act
		string text = role.GetImportantText(true);

		// Assert
		Assert.Contains("Photographer", text);
		Assert.DoesNotContain("crewImportantText", text);
	}

	[Fact]
	public void GetIntroDescription_WhenNotAwake_ReturnsCrewmateBlurb()
	{
		// Arrange
		this.context.SetLobbyMode(false);
		Photographer role = createInitializedPhotographer(3, 6, false, 8, false);

		// Act
		string desc = role.GetIntroDescription();

		// Assert
		Assert.Contains("CrewBlurb", desc);
	}

	[Fact]
	public void GetIntroDescription_WhenAwake_ReturnsPhotographerIntroDescription()
	{
		// Arrange
		this.context.SetLobbyMode(true);
		Photographer role = createInitializedPhotographer(3, 6, false, 8, false);

		// Act
		string desc = role.GetIntroDescription();

		// Assert
		Assert.Contains("PhotographerIntroDescription", desc);
	}

	[Fact]
	public void GetNameColor_WhenNotAwakeAndNotTruthColor_ReturnsWhite()
	{
		// Arrange
		this.context.SetLobbyMode(false);
		Photographer role = createInitializedPhotographer(3, 6, false, 8, false);

		// Act
		Color asleepColor = role.GetNameColor(false);

		// Assert
		Assert.Equal(Palette.White, asleepColor);
	}

	[Fact]
	public void GetNameColor_WhenTruthColor_ReturnsPhotographerVerdeSiena()
	{
		// Arrange
		this.context.SetLobbyMode(false);
		Photographer role = createInitializedPhotographer(3, 6, false, 8, false);

		// Act
		Color truthColor = role.GetNameColor(true);

		// Assert
		Assert.Equal(ColorPalette.PhotographerVerdeSiena, truthColor);
	}

	[Fact]
	public void CreateAbility_CreatesCountButtonWithCrewmateLabel()
	{
		// Arrange
		Photographer role = createInitializedPhotographer(0, 6, false, 8, false);

		// Act
		role.CreateAbility();

		// Assert
		Assert.NotNull(role.Button);
		CountBehavior behavior = Assert.IsType<CountBehavior>(role.Button!.Behavior);
		Assert.Equal(5, behavior.AbilityCount);
		Assert.Same(this.context.CrewmateLabelMaterialMock.Object, this.context.ButtonLabelTextMock.Object.fontMaterial);
	}

	[Fact]
	public void Update_WhenNotAwakeAndTaskGageBelowThreshold_StaysAsleepAndHidesButton()
	{
		// Arrange
		this.context.SetLobbyMode(false);
		Photographer role = createInitializedPhotographer(3, 6, false, 8, true);
		role.CreateAbility();
		this.context.ClearButtonSetActiveCalls();
		PlayerControl rolePlayer = RoleTestContext.CreatePlayerWithTasks(1, 0, 5, false, false);

		// Act
		role.Update(rolePlayer);

		// Assert
		Assert.False(role.IsAwake);
		Assert.False(role.HasOtherVision);
		Assert.Equal([false], this.context.ButtonSetActiveCalls);
	}

	[Fact]
	public void Update_WhenTaskGageMeetsAwakeUpgradeAndChatThresholds_AwakesAndShowsButton()
	{
		// Arrange
		this.context.SetLobbyMode(false);
		Photographer role = createInitializedPhotographer(3, 6, true, 8, true);
		role.CreateAbility();
		this.context.ClearButtonSetActiveCalls();
		PlayerControl rolePlayer = RoleTestContext.CreatePlayerWithTasks(1, 4, 5, false, false);

		// Act
		role.Update(rolePlayer);

		// Assert
		Assert.True(role.IsAwake);
		Assert.True(role.HasOtherVision);
		Assert.Equal([true], this.context.ButtonSetActiveCalls);
	}

	[Fact]
	public void HookReportButton_WhenChatUpgradeThresholdReached_EnqueuesRpcReport()
	{
		// Arrange
		this.context.SetLobbyMode(false);
		Photographer role = createInitializedPhotographer(3, 6, true, 8, true);
		role.CreateAbility();
		PlayerControl rolePlayer = RoleTestContext.CreatePlayerWithTasks(1, 4, 5, false, false);
		role.Update(rolePlayer);
		role.UseAbility();

		// Act
		role.HookReportButton(rolePlayer, this.context.LocalPlayerInfoMock.Object);

		// Assert
		Queue<IStringSerializer> reports = getChatReports();
		Assert.Single(reports);
		Assert.True(reports.Peek().IsRpc);
	}

	[Fact]
	public void IsAbilityUse_WhenNotAwake_ReturnsFalse()
	{
		// Arrange
		this.context.SetLobbyMode(false);
		Photographer role = createInitializedPhotographer(3, 6, false, 8, false);

		// Act
		bool result = role.IsAbilityUse();

		// Assert
		Assert.False(result);
	}

	[Fact]
	public void IsAbilityUse_WhenAwakeAndCommonUseTrue_ReturnsTrue()
	{
		// Arrange
		this.context.SetLobbyMode(false);
		Photographer role = createInitializedPhotographer(0, 6, false, 8, false);

		// Act
		bool result = role.IsAbilityUse();

		// Assert
		Assert.True(result);
	}

	[Fact]
	public void UseAbility_TakesPhotoAndFlashesScreen()
	{
		// Arrange
		this.context.SetLobbyMode(false);
		Photographer role = createInitializedPhotographer(0, 6, false, 8, false);

		// Act
		bool result = role.UseAbility();

		// Assert
		Assert.True(result);
		Assert.True(this.fullScreenMock.Object.enabled);
	}

	[Fact]
	public void HookReportButton_WhenNotAwake_DoesNotEnqueueReport()
	{
		// Arrange
		this.context.SetLobbyMode(false);
		Photographer role = createInitializedPhotographer(3, 6, false, 8, false);
		role.UseAbility();

		// Act
		role.HookReportButton(this.context.LocalPlayerMock.Object, this.context.LocalPlayerInfoMock.Object);

		// Assert
		Assert.False(MeetingReporter.Instance.HasChatReport);
	}

	[Fact]
	public void HookBodyReport_WhenAwake_EnqueuesTakenPhotoWithExpectedIsRpcFalse()
	{
		// Arrange
		this.context.SetLobbyMode(false);
		Photographer role = createInitializedPhotographer(0, 6, false, 8, false);
		role.UseAbility();

		// Act
		role.HookBodyReport(
			this.context.LocalPlayerMock.Object,
			this.context.LocalPlayerInfoMock.Object,
			this.context.LocalPlayerInfoMock.Object);

		// Assert
		Queue<IStringSerializer> reports = getChatReports();
		Assert.Single(reports);
		Assert.False(reports.Peek().IsRpc);
		Assert.Equal(StringSerializerType.PhotographerPhoto, reports.Peek().Type);
	}

	[Fact]
	public void ResetOnMeetingStart_HidesFlasher()
	{
		// Arrange
		this.context.SetLobbyMode(false);
		Photographer role = createInitializedPhotographer(0, 6, false, 8, false);
		role.UseAbility();
		if (!this.fullScreenMock.Object.enabled)
		{
			throw new InvalidOperationException("Expected flasher to be enabled before ResetOnMeetingStart.");
		}

		// Act
		role.ResetOnMeetingStart();

		// Assert
		Assert.False(this.fullScreenMock.Object.enabled);
	}

	[Fact]
	public void ResetOnMeetingEnd_ClearsPhotos()
	{
		// Arrange
		this.context.SetLobbyMode(false);
		Photographer role = createInitializedPhotographer(0, 6, false, 8, false);
		role.UseAbility();

		// Act
		role.ResetOnMeetingEnd(null);

		// Assert
		FieldInfo photoCreaterField = typeof(Photographer).GetField("photoCreater", BindingFlags.NonPublic | BindingFlags.Instance)!;
		object photoCreater = photoCreaterField.GetValue(role)!;
		PropertyInfo allPhotoProp = photoCreater.GetType().GetProperty("AllPhoto", BindingFlags.Public | BindingFlags.Instance)!;
		var allPhoto = (IReadOnlyList<Photographer.PhotoSerializer>)allPhotoProp.GetValue(photoCreater)!;
		Assert.Empty(allPhoto);
	}

	[Fact]
	public void PlayerPosInfo_SerializeAndDeserialize_WhenRoomSet_PreservesRoom()
	{
		// Arrange
		var (_, info1Mock) = RoleTestContext.CreatePlayerMock(2, "Alice", Vector3.zero, false, false);
		this.context.SetupGameData(info1Mock.Object);
		Photographer.PlayerPosInfo withRoom = new(info1Mock.Object, SystemTypes.Cafeteria);
		using RPCOperator.RpcCaller caller = RPCOperator.CreateCaller(RPCOperator.Command.MeetingReporterRpc);
		this.context.ResetRpcBuffers();
		withRoom.Serialize(caller);

		Mock<MessageReader> readerMock = new();
		readerMock.SetupSequence(r => r.ReadByte())
			.Returns((byte)this.context.WrittenPackedInts[0])
			.Returns(this.context.WrittenBytes[0]);

		// Act
		Photographer.PlayerPosInfo restored = Photographer.PlayerPosInfo.Deserialize(readerMock.Object);

		// Assert
		Assert.Equal("Alice", restored.PlayerName);
		Assert.Equal(SystemTypes.Cafeteria, restored.Room);
	}

	[Fact]
	public void PlayerPosInfo_SerializeAndDeserialize_WhenRoomNull_UsesHeliSabotageSentinelAndRestoresNull()
	{
		// Arrange
		var (_, infoMock) = RoleTestContext.CreatePlayerMock(3, "Bob", Vector3.zero, false, false);
		this.context.SetupGameData(infoMock.Object);
		Photographer.PlayerPosInfo withoutRoom = new(infoMock.Object, null);
		using RPCOperator.RpcCaller caller = RPCOperator.CreateCaller(RPCOperator.Command.MeetingReporterRpc);
		this.context.ResetRpcBuffers();
		withoutRoom.Serialize(caller);
		byte serializedRoom = this.context.WrittenBytes[0];

		Mock<MessageReader> readerMock = new();
		readerMock.SetupSequence(r => r.ReadByte())
			.Returns((byte)this.context.WrittenPackedInts[0])
			.Returns(serializedRoom);

		// Act
		Photographer.PlayerPosInfo restored = Photographer.PlayerPosInfo.Deserialize(readerMock.Object);

		// Assert
		Assert.Equal((byte)SystemTypes.HeliSabotage, serializedRoom);
		Assert.Equal("Bob", restored.PlayerName);
		Assert.Null(restored.Room);
	}

	[Fact]
	public void PhotoNameGenerator_SerializeAndDeserialize_RoundTrips()
	{
		// Arrange
		Photographer.PhotoNameGenerator original = new(ExtremeRoleType.Neutral, ExtremeRoleId.Jester, 1);
		using RPCOperator.RpcCaller caller = RPCOperator.CreateCaller(RPCOperator.Command.MeetingReporterRpc);
		this.context.ResetRpcBuffers();
		original.Serialize(caller);

		Mock<MessageReader> readerMock = new();
		readerMock.SetupSequence(r => r.ReadPackedInt32())
			.Returns(this.context.WrittenPackedInts[0])
			.Returns(this.context.WrittenPackedInts[1]);
		readerMock.SetupSequence(r => r.ReadByte())
			.Returns(this.context.WrittenBytes[0]);

		// Act
		Photographer.PhotoNameGenerator restored = Photographer.PhotoNameGenerator.Deserialize(readerMock.Object);

		// Assert
		Assert.Equal(original, restored);
	}

	[Fact]
	public void PhotoNameGenerator_ToString_WhenVanillaRole_IncludesVanillaNameTeamAndToken()
	{
		// Arrange
		Photographer.PhotoNameGenerator generator = new(ExtremeRoleType.Crewmate, (ExtremeRoleId)RoleTypes.Crewmate, 0);

		// Act
		string text = generator.ToString();

		// Assert
		Assert.Contains("Crewmate", text);
		Assert.Contains("NoName", text);
	}

	[Fact]
	public void PhotoNameGenerator_ToString_WhenCustomRole_IncludesRoleNameAndToken()
	{
		// Arrange
		Photographer.PhotoNameGenerator generator = new(ExtremeRoleType.Neutral, ExtremeRoleId.Jester, 1);

		// Act
		string text = generator.ToString();

		// Assert
		Assert.Contains("Jester", text);
		Assert.Contains("NewFile", text);
	}

	[Fact]
	public void PhotoSerializer_ToString_WhenOnlyOnePlayerOrLess_ReturnsOnlyMeOnPhoto()
	{
		// Arrange
		this.context.SetupGameData(this.context.LocalPlayerInfoMock.Object);
		Photographer.PhotoSerializer serializer = new(10.0f, false);

		// Act
		string text = serializer.ToString();

		// Assert
		Assert.Contains("onlyMeOnPhoto", text);
	}

	[Fact]
	public void PhotoSerializer_SerializeDeserializeAndToString_FiltersRangeAndIncludesRoomWhenUpgraded()
	{
		// Arrange
		var (_, nearInfo) = RoleTestContext.CreatePlayerMock(2, "Near", new Vector3(1.0f, 0f, 0f), false, false);
		var (_, farInfo) = RoleTestContext.CreatePlayerMock(3, "Far", new Vector3(50.0f, 0f, 0f), false, false);
		var (_, deadInfo) = RoleTestContext.CreatePlayerMock(4, "Dead", new Vector3(0.5f, 0f, 0f), true, false);
		this.context.SetupGameData(this.context.LocalPlayerInfoMock.Object, nearInfo.Object, farInfo.Object, deadInfo.Object);

		using Hook roomHook = new(
			tryGetPlayerRoomMethod,
			new TryGetPlayerRoomHook((_, _, out roomId) =>
			{
				roomId = SystemTypes.Cafeteria;
				return true;
			}));

		Photographer.PhotoSerializer original = new(5.0f, true);
		using RPCOperator.RpcCaller caller = RPCOperator.CreateCaller(RPCOperator.Command.MeetingReporterRpc);
		this.context.ResetRpcBuffers();
		original.Serialize(caller);

		Mock<MessageReader> readerMock = new();
		var intSeq = readerMock.SetupSequence(r => r.ReadPackedInt32());
		foreach (int v in this.context.WrittenPackedInts)
		{
			intSeq.Returns(v);
		}
		var byteSeq = readerMock.SetupSequence(r => r.ReadByte());
		byteSeq.Returns(this.context.WrittenBytes[0]);
		for (int i = 3; i < this.context.WrittenPackedInts.Count; i++)
		{
			byteSeq.Returns((byte)this.context.WrittenPackedInts[i]);
			byteSeq.Returns(this.context.WrittenBytes[i - 2]);
		}
		readerMock.Setup(r => r.ReadUInt64()).Returns(this.context.WrittenUlongs[0]);
		readerMock.Setup(r => r.ReadBoolean()).Returns(this.context.WrittenBools[0]);

		Photographer.PhotoSerializer restored = new();
		restored.Deserialize(readerMock.Object);

		// Act
		string text = restored.ToString();

		// Assert
		Assert.Contains("LocalPlayer", text);
		Assert.Contains("Near", text);
		Assert.Contains("Cafeteria", text);
		Assert.DoesNotContain("Far", text);
		Assert.DoesNotContain("Dead", text);
		Assert.DoesNotContain("onlyMeOnPhoto", text);
	}

	private Photographer createInitializedPhotographer(
		int awakeTaskGageSelection,
		int upgradePhotoTaskGageSelection,
		bool enableAllSendChat,
		int upgradeAllSendChatSelection,
		bool hasOtherVision)
	{
		Photographer role = new();
		role.CreateRoleAllOption();
		this.context.SetOptionSelection(role.Loader, Photographer.PhotographerOption.AwakeTaskGage, awakeTaskGageSelection);
		this.context.SetOptionSelection(role.Loader, Photographer.PhotographerOption.UpgradePhotoTaskGage, upgradePhotoTaskGageSelection);
		this.context.SetOptionSelection(role.Loader, Photographer.PhotographerOption.EnableAllSendChat, enableAllSendChat ? 1 : 0);
		this.context.SetOptionSelection(role.Loader, Photographer.PhotographerOption.UpgradeAllSendChatTaskGage, upgradeAllSendChatSelection);
		this.context.SetOptionSelection(role.Loader, RoleCommonOption.HasOtherVision, hasOtherVision ? 1 : 0);
		role.Initialize();
		return role;
	}

	private static Queue<IStringSerializer> getChatReports()
	{
		return (Queue<IStringSerializer>)chatReportField.GetValue(MeetingReporter.Instance)!;
	}
}
