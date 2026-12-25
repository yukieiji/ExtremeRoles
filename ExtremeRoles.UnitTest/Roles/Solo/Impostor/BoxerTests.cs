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

	public BoxerTests()
	{
		ExtremeRoles.GameMode.ExtremeGameModeManager.Create(AmongUs.GameOptions.GameModes.Normal);
		this.previousLeftHelper = MockVector2get_leftHelper.Instance;
		this.context = new RoleTestContext();
		this.context.AddCachedRoleSpriteBundle(ExtremeRoleId.Boxer);
		this.context.AddCachedAudio(Sound.Type.BoxerStraight);
		this.context.SetShipStatus(new Mock<ShipStatus>(IntPtr.Zero).Object);
		Mock<MockVector2get_leftHelper> leftHelper = new();
		leftHelper.Setup(h => h.Invoke()).Returns(new Vector2(-1f, 0f));
		MockVector2get_leftHelper.Instance = leftHelper.Object;
	}

	public void Dispose()
	{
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
	public void IsAbilityUse_AndUseAbility_DetectTargetInRange()
	{
		// Arrange
		Boxer role = createInitializedBoxer();
		ExtremeRoleManager.GameRole[1] = role;
		bool noTarget = role.IsAbilityUse();
		var (p2, p2Info) = RoleTestContext.CreatePlayerMock(2, "Crew", new Vector3(0.5f, 0f, 0f), false, false);
		ExtremeRoleManager.GameRole[2] = new SpecialCrew();
		this.context.SetupGameData(this.context.LocalPlayerInfoMock.Object, p2Info.Object);

		// Act
		bool hasTarget = role.IsAbilityUse();
		bool used = role.UseAbility();

		// Assert
		Assert.False(noTarget);
		Assert.True(hasTarget);
		Assert.True(used);
		Assert.Same(p2.Object, targetField.GetValue(role));
	}

	[Fact]
	public void UseChargedAbility_CoversNullZeroAndValidBranches()
	{
		// Arrange
		Boxer role = createInitializedBoxer();
		bool nullResult = role.UseChargedAbility(1.0f);

		var (p2, _) = RoleTestContext.CreatePlayerMock(2, "Crew", new Vector3(1.0f, 0f, 0f), false, false);
		targetField.SetValue(role, p2.Object);
		bool zeroResult = role.UseChargedAbility(0.0f);

		this.context.ResetRpcBuffers();

		// Act - valid direction
		bool validResult = role.UseChargedAbility(1.0f);
		role.ResetOnMeetingStart();
		role.ResetOnMeetingEnd(null);

		// Assert
		Assert.False(nullResult);
		Assert.False(zeroResult);
		Assert.True(validResult);
		Assert.True(this.context.StartRpcCallCount >= 1);
		Assert.Contains((byte)2, this.context.WrittenBytes);
	}

	[Fact]
	public void UseChargedAbility_WhenDirectionZeroAndCosmeticsPresent_UsesFlipX()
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
		Assert.True(used);
		Assert.Contains(-1.0f, this.context.WrittenFloats);
	}

	[Fact]
	public void AbilityOps_HandlesMismatchAndStartsCoroutineForLocalTarget()
	{
		// Arrange
		Boxer role = createInitializedBoxer();
		ExtremeRoleManager.GameRole[2] = role;
		Mock<MessageReader> wrongMock = new(IntPtr.Zero);
		wrongMock.SetupSequence(r => r.ReadByte()).Returns((byte)2).Returns((byte)99);
		wrongMock.SetupSequence(r => r.ReadSingle()).Returns(1.0f).Returns(0.0f);
		MessageReader wrongReader = wrongMock.Object;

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
		Boxer.AbilityOps(in wrongReader);
		int callsAfterWrong = coroutineCalls;
		Boxer.AbilityOps(in validReader);

		// Assert
		Assert.Equal(0, callsAfterWrong);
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
