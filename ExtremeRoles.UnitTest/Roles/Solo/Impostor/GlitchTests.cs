using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;

using BepInEx.Unity.IL2CPP.Utils;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using MonoMod.RuntimeDetour;
using Moq;
using UnityEngine;
using Xunit;

using ExtremeRoles.Compat.Interface;
using ExtremeRoles.Module.CustomOption;
using ExtremeRoles.Module.SystemType;
using ExtremeRoles.Module.SystemType.Roles;
using ExtremeRoles.Roles;
using ExtremeRoles.Roles.Solo.Impostor;

#nullable enable

namespace ExtremeRoles.UnitTest.Roles.Solo.Impostor;

[Collection(nameof(MockSetupHelper.SetupUnityCommonMocks))]
public sealed class GlitchTests : IDisposable
{
	private static readonly FieldInfo allPosField = typeof(Glitch)
		.GetField("allPos", BindingFlags.NonPublic | BindingFlags.Instance)!;

	private delegate Coroutine StartCoroutineOrig(MonoBehaviour self, IEnumerator routine);
	private delegate Coroutine StartCoroutineHook(StartCoroutineOrig orig, MonoBehaviour self, IEnumerator routine);

	private readonly RoleTestContext context;

	public GlitchTests()
	{
		this.context = new RoleTestContext();
		this.context.AddCachedRoleSpriteBundle(ExtremeRoleId.Glitch);
		this.context.SetShipStatus(new Mock<ShipStatus>(IntPtr.Zero).Object);
	}

	public void Dispose()
	{
		this.context.Dispose();
	}

	[Fact]
	public void CreateRoleAllOption_Initialize_AndCreateAbility_RegisterGlitchSystem()
	{
		// Arrange
		int groupId = ExtremeRoleManager.GetRoleGroupId(ExtremeRoleId.Glitch);
		Glitch role = createInitializedGlitch();

		// Act
		role.CreateAbility();

		// Assert
		bool exists = OptionManager.Instance.TryGetCategory(OptionTab.ImpostorTab, groupId, out var category);
		Assert.True(exists);
		Assert.NotNull(category);
		Assert.NotNull(role.Button);
		Assert.True(ExtremeSystemTypeManager.Instance.TryGet<GlitchDummySystem>(ExtremeSystemType.GlitchDummySystem, out _));
	}

	[Fact]
	public void IsAbilityUse_PicksClosestConsoleWithinRange_AndReturnsFalseOtherwise()
	{
		// Arrange
		Glitch role = createInitializedGlitch();
		var posList = (List<(SystemConsoleType, Vector2)>)allPosField.GetValue(role)!;
		posList.Add((SystemConsoleType.SecurityCamera, new Vector2(1.0f, 0.0f)));
		posList.Add((SystemConsoleType.AdminModule, new Vector2(0.5f, 0.0f)));
		posList.Add((SystemConsoleType.VitalsLabel, new Vector2(5.0f, 0.0f)));

		// Act - closest is AdminModule (0.5f <= 1.5f)
		bool inRange = role.IsAbilityUse();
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
		bool used = role.UseAbility();
		bool secondUse = role.UseAbility();

		// Act - cannot move returns false
		this.context.LocalPlayerMock.SetupGet(p => p.CanMove).Returns(false);
		bool cannotMove = role.IsAbilityUse();

		// Act - player far away returns false
		this.context.LocalPlayerMock.SetupGet(p => p.CanMove).Returns(true);
		this.context.LocalPlayerMock.Setup(p => p.GetTruePosition()).Returns(new Vector2(20f, 20f));
		bool outOfRange = role.IsAbilityUse();

		role.ResetOnMeetingStart();
		role.ResetOnMeetingEnd(null);

		// Assert
		Assert.True(inRange);
		Assert.True(used);
		Assert.Equal(1, coroutineCalls);
		Assert.False(secondUse);
		Assert.False(cannotMove);
		Assert.False(outOfRange);
	}

	[Fact]
	public void IsAbilityUse_WhenAllPosEmpty_DiscoversMapConsoles()
	{
		// Arrange
		Glitch role = createInitializedGlitch();
		Mock<ShipStatus> ship = new(IntPtr.Zero);
		ship.SetupGet(s => s.AllCameras).Returns(new Il2CppReferenceArray<SurvCamera>(0));
		this.context.SetShipStatus(ship.Object);
		var prevFind = MockObjectFindObjectsOfTypeHelper3.Instance;
		Mock<MockObjectFindObjectsOfTypeHelper3> findHelper = new();
		findHelper.Setup(h => h.Invoke<SystemConsole>()).Returns(new Il2CppReferenceArray<SystemConsole>(0));
		findHelper.Setup(h => h.Invoke<MapConsole>()).Returns(new Il2CppReferenceArray<MapConsole>(0));
		MockObjectFindObjectsOfTypeHelper3.Instance = findHelper.Object;
		try
		{
			// Act
			bool canUse = role.IsAbilityUse();

			// Assert
			Assert.False(canUse);
		}
		finally
		{
			MockObjectFindObjectsOfTypeHelper3.Instance = prevFind!;
		}
	}

	private static Glitch createInitializedGlitch()
	{
		Glitch role = new();
		role.CreateRoleAllOption();
		role.Initialize();
		return role;
	}
}
