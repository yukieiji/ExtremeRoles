using System;
using System.Collections;
using System.Reflection;

using BepInEx.Unity.IL2CPP.Utils;
using Hazel;
using MonoMod.RuntimeDetour;
using Moq;
using UnityEngine;
using Xunit;

using ExtremeRoles.Helper;
using ExtremeRoles.Module.CustomOption;
using ExtremeRoles.Performance;
using ExtremeRoles.Roles;
using ExtremeRoles.Roles.Solo.Crewmate;
using ExtremeRoles.Roles.Solo.Impostor;

#nullable enable

namespace ExtremeRoles.UnitTest.Roles.Solo.Impostor;

[Collection(nameof(MockSetupHelper.SetupUnityCommonMocks))]
public sealed class BoxerTests : IDisposable
{
	private static readonly FieldInfo targetField = typeof(Boxer)
		.GetField("target", BindingFlags.NonPublic | BindingFlags.Instance)!;

	private delegate Coroutine StartCoroutineOrig(MonoBehaviour self, IEnumerator routine);
	private delegate Coroutine StartCoroutineHook(StartCoroutineOrig orig, MonoBehaviour self, IEnumerator routine);

	private readonly RoleTestContext context;
	private readonly MockVector2get_leftHelper? previousLeftHelper;
	private readonly MockVector2get_rightHelper? previousRightHelper;

	public BoxerTests()
	{
		this.previousLeftHelper = MockVector2get_leftHelper.Instance;
		this.previousRightHelper = MockVector2get_rightHelper.Instance;
		this.context = new RoleTestContext();
		try
		{
			this.context.AddCachedRoleSpriteBundle(ExtremeRoleId.Boxer);
			this.context.AddCachedAudio(Sound.Type.BoxerStraight);
			this.context.SetShipStatus(new Mock<ShipStatus>(IntPtr.Zero).Object);

			Mock<MockVector2get_leftHelper> leftHelper = new();
			leftHelper.Setup(h => h.Invoke()).Returns(new Vector2(-1f, 0f));
			MockVector2get_leftHelper.Instance = leftHelper.Object;

			Mock<MockVector2get_rightHelper> rightHelper = new();
			rightHelper.Setup(h => h.Invoke()).Returns(new Vector2(1f, 0f));
			MockVector2get_rightHelper.Instance = rightHelper.Object;
		}
		catch
		{
			Dispose();
			throw;
		}
	}

	public void Dispose()
	{
		MockVector2get_rightHelper.Instance = this.previousRightHelper!;
		MockVector2get_leftHelper.Instance = this.previousLeftHelper!;
		this.context.Dispose();
	}

	[Fact]
	public void CreateRoleAllOption_AndCreateAbility_ConfigureDefaultsAndButton()
	{
		// Arrange
		int groupId = ExtremeRoleManager.GetRoleGroupId(ExtremeRoleId.Boxer);
		Boxer role = createInitializedBoxer();

		// Act
		role.CreateAbility();

		// Assert
		bool exists = OptionManager.Instance.TryGetCategory(OptionTab.ImpostorTab, groupId, out var category);
		Assert.True(exists);
		Assert.NotNull(category);
		Assert.NotNull(role.Button);
	}

	[Fact]
	public void IsAbilityUse_WhenNoTargetInRange_ReturnsFalse()
	{
		// Arrange
		Boxer role = createInitializedBoxer();
		ExtremeRoleManager.GameRole[1] = role;

		// Act
		bool hasTarget = role.IsAbilityUse();

		// Assert
		Assert.False(hasTarget);
		Assert.Null(targetField.GetValue(role));
	}

	[Fact]
	public void IsAbilityUse_WhenTargetInRange_ReturnsTrueAndCachesTarget()
	{
		// Arrange
		Boxer role = createInitializedBoxer();
		ExtremeRoleManager.GameRole[1] = role;
		var (p2, p2Info) = RoleTestContext.CreatePlayerMock(2, "Crew", new Vector3(0.5f, 0f, 0f), false, false);
		ExtremeRoleManager.GameRole[2] = new SpecialCrew();
		this.context.SetupGameData(this.context.LocalPlayerInfoMock.Object, p2Info.Object);

		// Act
		bool hasTarget = role.IsAbilityUse();

		// Assert
		Assert.True(hasTarget);
		Assert.Same(p2.Object, targetField.GetValue(role));
	}

	[Fact]
	public void UseChargedAbility_WhenTargetNull_ReturnsFalseAndDoesNotSendRpc()
	{
		// Arrange
		Boxer role = createInitializedBoxer();
		this.context.ResetRpcBuffers();

		// Act
		bool result = role.UseChargedAbility(1.0f);

		// Assert
		Assert.False(result);
		Assert.Equal(0, this.context.StartRpcCallCount);
	}

	[Fact]
	public void UseChargedAbility_WhenChargeFactorZero_ReturnsFalseAndDoesNotSendRpc()
	{
		// Arrange
		Boxer role = createInitializedBoxer();
		var (p2, _) = RoleTestContext.CreatePlayerMock(2, "Crew", new Vector3(1.0f, 0f, 0f), false, false);
		targetField.SetValue(role, p2.Object);
		this.context.ResetRpcBuffers();

		// Act
		bool result = role.UseChargedAbility(0.0f);

		// Assert
		Assert.False(result);
		Assert.Equal(0, this.context.StartRpcCallCount);
	}

	[Fact]
	public void UseChargedAbility_WhenValidTarget_SendsExpectedRpcPayload()
	{
		// Arrange
		Boxer role = createInitializedBoxer();
		var (p2, _) = RoleTestContext.CreatePlayerMock(2, "Crew", new Vector3(1.0f, 0f, 0f), false, false);
		targetField.SetValue(role, p2.Object);
		this.context.ResetRpcBuffers();

		// Act
		bool validResult = role.UseChargedAbility(1.0f);

		// Assert
		byte[] expectedBytes = [(byte)1, (byte)2];
		Assert.True(validResult);
		Assert.Equal(1, this.context.StartRpcCallCount);
		Assert.Equal(expectedBytes, this.context.WrittenBytes);
		Assert.Equal(2, this.context.WrittenFloats.Count);
		Assert.Equal(1.0f, this.context.WrittenFloats[0], 3);
		Assert.Equal(0.0f, this.context.WrittenFloats[1], 3);
	}

	[Fact]
	public void UseChargedAbility_WhenDirectionZeroAndFlipXTrue_UsesLeftDirection()
	{
		// Arrange
		Boxer role = createInitializedBoxer();
		var (p2, _) = RoleTestContext.CreatePlayerMock(2, "Crew", Vector3.zero, false, false);
		targetField.SetValue(role, p2.Object);
		Mock<CosmeticsLayer> cosmetics = new(IntPtr.Zero);
		cosmetics.SetupGet(c => c.FlipX).Returns(true);
		this.context.LocalPlayerMock.SetupGet(p => p.cosmetics).Returns(cosmetics.Object);
		this.context.ResetRpcBuffers();

		// Act
		bool used = role.UseChargedAbility(1.0f);

		// Assert
		byte[] expectedBytes = [(byte)1, (byte)2];
		Assert.True(used);
		Assert.Equal(1, this.context.StartRpcCallCount);
		Assert.Equal(expectedBytes, this.context.WrittenBytes);
		Assert.Equal(-1.0f, this.context.WrittenFloats[0], 3);
		Assert.Equal(0.0f, this.context.WrittenFloats[1], 3);
	}

	[Fact]
	public void UseChargedAbility_WhenDirectionZeroAndFlipXFalse_UsesRightDirection()
	{
		// Arrange
		Boxer role = createInitializedBoxer();
		var (p2, _) = RoleTestContext.CreatePlayerMock(2, "Crew", Vector3.zero, false, false);
		targetField.SetValue(role, p2.Object);
		Mock<CosmeticsLayer> cosmetics = new(IntPtr.Zero);
		cosmetics.SetupGet(c => c.FlipX).Returns(false);
		this.context.LocalPlayerMock.SetupGet(p => p.cosmetics).Returns(cosmetics.Object);
		this.context.ResetRpcBuffers();

		// Act
		bool used = role.UseChargedAbility(1.0f);

		// Assert
		byte[] expectedBytes = [(byte)1, (byte)2];
		Assert.True(used);
		Assert.Equal(1, this.context.StartRpcCallCount);
		Assert.Equal(expectedBytes, this.context.WrittenBytes);
		Assert.Equal(1.0f, this.context.WrittenFloats[0], 3);
		Assert.Equal(0.0f, this.context.WrittenFloats[1], 3);
	}

	[Fact]
	public void AbilityOps_WhenTargetIdMismatch_DoesNotStartCoroutine()
	{
		// Arrange
		Boxer role = createInitializedBoxer();
		ExtremeRoleManager.GameRole[2] = role;
		Mock<MessageReader> wrongMock = new(IntPtr.Zero);
		wrongMock.SetupSequence(r => r.ReadByte()).Returns((byte)2).Returns((byte)99);
		wrongMock.SetupSequence(r => r.ReadSingle()).Returns(1.0f).Returns(0.0f);
		MessageReader wrongReader = wrongMock.Object;

		int coroutineCalls = 0;
		MethodInfo startCoroutineMethod = typeof(MonoBehaviourExtensions).GetMethod(
			nameof(MonoBehaviourExtensions.StartCoroutine),
			[typeof(MonoBehaviour), typeof(IEnumerator)])!;
		using Hook hook = new(
			startCoroutineMethod,
			new StartCoroutineHook((orig, self, routine) =>
			{
				coroutineCalls++;
				return null!;
			}));

		// Act
		Boxer.AbilityOps(in wrongReader);

		// Assert
		Assert.Equal(0, coroutineCalls);
	}

	[Fact]
	public void AbilityOps_WhenTargetPlayerNull_DoesNotStartCoroutine()
	{
		// Arrange
		Boxer role = createInitializedBoxer();
		ExtremeRoleManager.GameRole[2] = role;
		this.context.SetupGameData();
		PlayerCache.RemovePlayerControl(p => p.PlayerId == 1);
		Mock<MessageReader> readerMock = new(IntPtr.Zero);
		readerMock.SetupSequence(r => r.ReadByte()).Returns((byte)2).Returns((byte)1);
		readerMock.SetupSequence(r => r.ReadSingle()).Returns(1.0f).Returns(0.0f);
		MessageReader reader = readerMock.Object;

		int coroutineCalls = 0;
		MethodInfo startCoroutineMethod = typeof(MonoBehaviourExtensions).GetMethod(
			nameof(MonoBehaviourExtensions.StartCoroutine),
			[typeof(MonoBehaviour), typeof(IEnumerator)])!;
		using Hook hook = new(
			startCoroutineMethod,
			new StartCoroutineHook((orig, self, routine) =>
			{
				coroutineCalls++;
				return null!;
			}));

		// Act
		Boxer.AbilityOps(in reader);

		// Assert
		Assert.Equal(0, coroutineCalls);
	}

	[Fact]
	public void AbilityOps_WhenTargetMatchesLocalPlayer_StartsCoroutine()
	{
		// Arrange
		Boxer role = createInitializedBoxer();
		ExtremeRoleManager.GameRole[2] = role;
		Mock<MessageReader> validMock = new(IntPtr.Zero);
		validMock.SetupSequence(r => r.ReadByte()).Returns((byte)2).Returns((byte)1);
		validMock.SetupSequence(r => r.ReadSingle()).Returns(1.0f).Returns(0.0f);
		MessageReader validReader = validMock.Object;

		int coroutineCalls = 0;
		MethodInfo startCoroutineMethod = typeof(MonoBehaviourExtensions).GetMethod(
			nameof(MonoBehaviourExtensions.StartCoroutine),
			[typeof(MonoBehaviour), typeof(IEnumerator)])!;
		using Hook hook = new(
			startCoroutineMethod,
			new StartCoroutineHook((orig, self, routine) =>
			{
				coroutineCalls++;
				return null!;
			}));

		// Act
		Boxer.AbilityOps(in validReader);

		// Assert
		Assert.Equal(1, coroutineCalls);
	}

	private static Boxer createInitializedBoxer()
	{
		Boxer role = new();
		role.CreateRoleAllOption();
		role.Initialize();
		return role;
	}
}
