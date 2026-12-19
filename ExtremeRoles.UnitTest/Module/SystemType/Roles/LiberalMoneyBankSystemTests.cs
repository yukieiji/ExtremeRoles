using System;
using System.IO;
using System.Text;

using Hazel;
using Moq;
using Xunit;

using ExtremeRoles.GameMode.RoleSelector;
using ExtremeRoles.Module.GameResult;
using ExtremeRoles.Module.SystemType;
using ExtremeRoles.Module.SystemType.Roles;

#nullable enable

namespace ExtremeRoles.UnitTest.Module.SystemType.Roles;

[Collection(nameof(MockSetupHelper.SetupUnityCommonMocks))]
public sealed class LiberalMoneyBankSystemTests
{
	public LiberalMoneyBankSystemTests()
	{
		MockSetupHelper.SetupUnityCommonMocks();
		ExtremeRolesPlugin plugin = MockSetupHelper.SetupMockExtremeRolePlugin();
		MockSetupHelper.SetupMockConfig(plugin);

		Mock<MockMeetingHudget_InstanceHelper> mockMeetingHelper = new Mock<MockMeetingHudget_InstanceHelper>();
		mockMeetingHelper.Setup(h => h.Invoke()).Returns((MeetingHud)null!);
		MockMeetingHudget_InstanceHelper.Instance = mockMeetingHelper.Object;

		MockSetupHelper.SetupExtremeSystemTypeManagerMock();
	}

	[Fact]
	public void DeltaInfo_SerializeAndDeserialize_RoundtripPreservesAllFields()
	{
		// Arrange
		LiberalMoneyBankSystem.DeltaInfo original = createDeltaInfo(
			3,
			LiberalMoneyHistory.Reason.AddOnTask,
			12.5f,
			0.25f);
		using MemoryStream stream = new MemoryStream();
		using BinaryWriter binaryWriter = new BinaryWriter(stream, Encoding.UTF8, true);
		Mock<MessageWriter> writer = createStreamWriter(binaryWriter);

		// Act
		original.Serialize(writer.Object);
		long writtenLength = stream.Length;
		stream.Position = 0;
		using BinaryReader binaryReader = new BinaryReader(stream, Encoding.UTF8, true);
		Mock<MessageReader> reader = createStreamReader(binaryReader);
		LiberalMoneyBankSystem.DeltaInfo deserialized = new LiberalMoneyBankSystem.DeltaInfo(reader.Object);

		// Assert
		Assert.Equal(10L, writtenLength);
		Assert.Equal(writtenLength, stream.Position);
		Assert.Equal((byte)3, deserialized.PlayerId);
		Assert.Equal(LiberalMoneyHistory.Reason.AddOnTask, deserialized.Reason);
		Assert.Equal(12.5f, deserialized.Money);
		Assert.Equal(0.25f, deserialized.Boost);
		Assert.True(deserialized.IsDirty);
	}

	[Theory]
	[InlineData(0.0f, 0.0f, false)]
	[InlineData(5.0f, 0.0f, true)]
	[InlineData(0.0f, 0.5f, true)]
	public void DeltaInfo_IsDirty_ReturnsExpectedForMoneyAndBoost(float money, float boost, bool expected)
	{
		// Arrange
		LiberalMoneyBankSystem.DeltaInfo delta = createDeltaInfo(
			1,
			LiberalMoneyHistory.Reason.AddOnTask,
			money,
			boost);

		// Act
		bool isDirty = delta.IsDirty;

		// Assert
		Assert.Equal(expected, isDirty);
	}

	[Fact]
	public void SerializeAndDeserialize_HostToClientRoundtrip_SyncsMultipleDeltasAndClearsDirty()
	{
		// Arrange
		LiberalMoneyBankSystem hostSystem = createSystem(100);
		LiberalMoneyBankSystem clientSystem = createSystem(100);

		using MemoryStream opsStream1 = createAddOpsStream(2, LiberalMoneyHistory.Reason.AddOnTask, 5.0f, 0.5f);
		using BinaryReader opsReader1 = new BinaryReader(opsStream1, Encoding.UTF8, true);
		hostSystem.UpdateSystem(null!, createStreamReader(opsReader1).Object);

		using MemoryStream opsStream2 = createAddOpsStream(1, LiberalMoneyHistory.Reason.AddOnKill, 10.0f, 0.0f);
		using BinaryReader opsReader2 = new BinaryReader(opsStream2, Encoding.UTF8, true);
		hostSystem.UpdateSystem(null!, createStreamReader(opsReader2).Object);

		using MemoryStream syncStream = new MemoryStream();
		using BinaryWriter syncWriter = new BinaryWriter(syncStream, Encoding.UTF8, true);
		Mock<MessageWriter> writer = createStreamWriter(syncWriter);

		// Act
		hostSystem.Serialize(writer.Object, false);
		syncStream.Position = 0;
		using BinaryReader syncReader = new BinaryReader(syncStream, Encoding.UTF8, true);
		Mock<MessageReader> reader = createStreamReader(syncReader);
		clientSystem.Deserialize(reader.Object, false);

		// Assert
		Assert.False(hostSystem.IsDirty);
		Assert.Empty(hostSystem.delta);
		Assert.Equal(22.5f, hostSystem.Money);
		Assert.Equal(22.5f, clientSystem.Money);
		Assert.Equal(syncStream.Length, syncStream.Position);
	}

	[Fact]
	public void UpdateSystem_WhenPlayerLocked_SkipsAddMoney()
	{
		// Arrange
		LiberalMoneyBankSystem system = createSystem(100);
		using MemoryStream lockStream = createLockOpsStream(LiberalMoneyBankSystem.Ops.Lock, 4);
		using BinaryReader lockReader = new BinaryReader(lockStream, Encoding.UTF8, true);
		system.UpdateSystem(null!, createStreamReader(lockReader).Object);

		using MemoryStream addStream = createAddOpsStream(4, LiberalMoneyHistory.Reason.AddOnKill, 10.0f, 0.5f);
		using BinaryReader addReader = new BinaryReader(addStream, Encoding.UTF8, true);

		// Act
		system.UpdateSystem(null!, createStreamReader(addReader).Object);

		// Assert
		Assert.Equal(0.0f, system.Money);
		Assert.False(system.IsDirty);
		Assert.Empty(system.delta);
	}

	[Fact]
	public void UpdateSystem_WhenPlayerUnlocked_AppliesAddMoney()
	{
		// Arrange
		LiberalMoneyBankSystem system = createSystem(100);
		using MemoryStream lockStream = createLockOpsStream(LiberalMoneyBankSystem.Ops.Lock, 4);
		using BinaryReader lockReader = new BinaryReader(lockStream, Encoding.UTF8, true);
		system.UpdateSystem(null!, createStreamReader(lockReader).Object);

		using MemoryStream unlockStream = createLockOpsStream(LiberalMoneyBankSystem.Ops.UnLock, 4);
		using BinaryReader unlockReader = new BinaryReader(unlockStream, Encoding.UTF8, true);
		system.UpdateSystem(null!, createStreamReader(unlockReader).Object);

		using MemoryStream addStream = createAddOpsStream(4, LiberalMoneyHistory.Reason.AddOnKill, 10.0f, 0.5f);
		using BinaryReader addReader = new BinaryReader(addStream, Encoding.UTF8, true);

		// Act
		system.UpdateSystem(null!, createStreamReader(addReader).Object);

		// Assert
		Assert.Equal(15.0f, system.Money);
		Assert.True(system.IsDirty);
		Assert.Single(system.delta);
	}

	[Fact]
	public void MarkClean_WhenDirty_ClearsDeltasAndResetsIsDirty()
	{
		// Arrange
		LiberalMoneyBankSystem system = createSystem(100);
		using MemoryStream addStream = createAddOpsStream(2, LiberalMoneyHistory.Reason.AddOnTask, 5.0f, 0.0f);
		using BinaryReader addReader = new BinaryReader(addStream, Encoding.UTF8, true);
		system.UpdateSystem(null!, createStreamReader(addReader).Object);

		// Act
		system.MarkClean();

		// Assert
		Assert.False(system.IsDirty);
		Assert.Empty(system.delta);
	}

	private static Mock<MessageWriter> createStreamWriter(BinaryWriter binaryWriter)
	{
		Mock<MessageWriter> writer = new Mock<MessageWriter>(IntPtr.Zero);
		writer.Setup(w => w.Write(It.IsAny<byte>())).Callback<byte>(b => binaryWriter.Write(b));
		writer.Setup(w => w.Write(It.IsAny<float>())).Callback<float>(f => binaryWriter.Write(f));
		writer.Setup(w => w.WritePacked(It.IsAny<int>())).Callback<int>(v => binaryWriter.Write7BitEncodedInt(v));
		return writer;
	}

	private static Mock<MessageReader> createStreamReader(BinaryReader binaryReader)
	{
		Mock<MessageReader> reader = new Mock<MessageReader>(IntPtr.Zero);
		reader.Setup(r => r.ReadByte()).Returns(() => binaryReader.ReadByte());
		reader.Setup(r => r.ReadSingle()).Returns(() => binaryReader.ReadSingle());
		reader.Setup(r => r.ReadPackedInt32()).Returns(() => binaryReader.Read7BitEncodedInt());
		return reader;
	}

	private static LiberalMoneyBankSystem createSystem(int winMoney)
	{
		Mock<ILiberalOptionLoader> option = new Mock<ILiberalOptionLoader>();
		option.Setup(o => o.GetValue<LiberalGlobalSetting, int>(LiberalGlobalSetting.WinMoney)).Returns(winMoney);
		return new LiberalMoneyBankSystem(option.Object);
	}

	private static LiberalMoneyBankSystem.DeltaInfo createDeltaInfo(
		byte playerId,
		LiberalMoneyHistory.Reason reason,
		float money,
		float boost)
	{
		using MemoryStream stream = new MemoryStream();
		using BinaryWriter binaryWriter = new BinaryWriter(stream, Encoding.UTF8, true);
		binaryWriter.Write(playerId);
		binaryWriter.Write((byte)reason);
		binaryWriter.Write(money);
		binaryWriter.Write(boost);
		stream.Position = 0;

		using BinaryReader binaryReader = new BinaryReader(stream, Encoding.UTF8, true);
		return new LiberalMoneyBankSystem.DeltaInfo(createStreamReader(binaryReader).Object);
	}

	private static MemoryStream createAddOpsStream(
		byte playerId,
		LiberalMoneyHistory.Reason reason,
		float money,
		float boost)
	{
		MemoryStream stream = new MemoryStream();
		using BinaryWriter binaryWriter = new BinaryWriter(stream, Encoding.UTF8, true);
		binaryWriter.Write((byte)LiberalMoneyBankSystem.Ops.Add);
		binaryWriter.Write(playerId);
		binaryWriter.Write((byte)reason);
		binaryWriter.Write(money);
		binaryWriter.Write(boost);
		stream.Position = 0;
		return stream;
	}

	private static MemoryStream createLockOpsStream(LiberalMoneyBankSystem.Ops ops, byte playerId)
	{
		MemoryStream stream = new MemoryStream();
		using BinaryWriter binaryWriter = new BinaryWriter(stream, Encoding.UTF8, true);
		binaryWriter.Write((byte)ops);
		binaryWriter.Write(playerId);
		stream.Position = 0;
		return stream;
	}
}
