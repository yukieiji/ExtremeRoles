using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;

using AmongUs.GameOptions;
using BepInEx.Unity.IL2CPP.Utils;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using MonoMod.RuntimeDetour;
using Moq;
using UnityEngine;
using Xunit;

using ExtremeRoles.Compat.Interface;
using ExtremeRoles.Helper;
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

	private static readonly FieldInfo consoleField = typeof(Glitch)
		.GetField("console", BindingFlags.NonPublic | BindingFlags.Instance)!;

	private delegate Coroutine StartCoroutineOrig(MonoBehaviour self, IEnumerator routine);
	private delegate Coroutine StartCoroutineHook(StartCoroutineOrig orig, MonoBehaviour self, IEnumerator routine);

	private readonly RoleTestContext context;
	private readonly MockObjectFindObjectsOfTypeHelper3? previousFindObjectsHelper;
	private readonly MockGameOptionsManagerget_InstanceHelper? previousGameOptionsHelper;

	public GlitchTests()
	{
		this.previousFindObjectsHelper = MockObjectFindObjectsOfTypeHelper3.Instance;
		this.previousGameOptionsHelper = MockGameOptionsManagerget_InstanceHelper.Instance;
		this.context = new RoleTestContext();
		try
		{
			this.context.AddCachedRoleSpriteBundle(ExtremeRoleId.Glitch);
			this.context.SetShipStatus(new Mock<ShipStatus>(IntPtr.Zero).Object);
		}
		catch
		{
			Dispose();
			throw;
		}
	}

	public void Dispose()
	{
		MockGameOptionsManagerget_InstanceHelper.Instance = this.previousGameOptionsHelper!;
		MockObjectFindObjectsOfTypeHelper3.Instance = this.previousFindObjectsHelper!;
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
	public void IsAbilityUse_PicksClosestConsoleWithinRange()
	{
		// Arrange
		Glitch role = createInitializedGlitch();
		List<(SystemConsoleType, Vector2)> posList = (List<(SystemConsoleType, Vector2)>)allPosField.GetValue(role)!;
		posList.Add((SystemConsoleType.SecurityCamera, new Vector2(1.0f, 0.0f)));
		posList.Add((SystemConsoleType.AdminModule, new Vector2(0.5f, 0.0f)));
		posList.Add((SystemConsoleType.VitalsLabel, new Vector2(5.0f, 0.0f)));

		// Act
		bool canUse = role.IsAbilityUse();

		// Assert
		Assert.True(canUse);
		Assert.Equal(SystemConsoleType.AdminModule, (SystemConsoleType)consoleField.GetValue(role)!);
	}

	[Fact]
	public void IsAbilityUse_WhenCannotMove_ReturnsFalse()
	{
		// Arrange
		Glitch role = createInitializedGlitch();
		List<(SystemConsoleType, Vector2)> posList = (List<(SystemConsoleType, Vector2)>)allPosField.GetValue(role)!;
		posList.Add((SystemConsoleType.AdminModule, new Vector2(0.5f, 0.0f)));
		this.context.LocalPlayerMock.SetupGet(p => p.CanMove).Returns(false);

		// Act
		bool canUse = role.IsAbilityUse();

		// Assert
		Assert.False(canUse);
	}

	[Fact]
	public void IsAbilityUse_WhenAllConsolesOutOfRange_ReturnsFalse()
	{
		// Arrange
		Glitch role = createInitializedGlitch();
		List<(SystemConsoleType, Vector2)> posList = (List<(SystemConsoleType, Vector2)>)allPosField.GetValue(role)!;
		posList.Add((SystemConsoleType.AdminModule, new Vector2(0.5f, 0.0f)));
		this.context.LocalPlayerMock.Setup(p => p.GetTruePosition()).Returns(new Vector2(20f, 20f));

		// Act
		bool canUse = role.IsAbilityUse();

		// Assert
		Assert.False(canUse);
	}

	[Fact]
	public void UseAbility_WhenConsoleSelected_StartsCoroutineAndClearsSelection()
	{
		// Arrange
		Glitch role = createInitializedGlitch();
		List<(SystemConsoleType, Vector2)> posList = (List<(SystemConsoleType, Vector2)>)allPosField.GetValue(role)!;
		posList.Add((SystemConsoleType.AdminModule, new Vector2(0.5f, 0.0f)));
		role.IsAbilityUse();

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
		bool used = role.UseAbility();

		// Assert
		Assert.True(used);
		Assert.Equal(1, coroutineCalls);
		Assert.Equal(SystemConsoleType.EmergencyButton, (SystemConsoleType)consoleField.GetValue(role)!);
	}

	[Fact]
	public void UseAbility_WhenNoConsoleSelected_ReturnsFalseAndDoesNotStartCoroutine()
	{
		// Arrange
		Glitch role = createInitializedGlitch();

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
		bool used = role.UseAbility();

		// Assert
		Assert.False(used);
		Assert.Equal(0, coroutineCalls);
	}

	[Fact]
	public void IsAbilityUse_WhenAllPosEmptyAndSkeldConsolePresent_DiscoversAndSelectsConsole()
	{
		// Arrange
		Glitch role = createInitializedGlitch();
		setMapId(0);

		Mock<GameObject> secGo = new(IntPtr.Zero);
		secGo.SetupGet(g => g.name).Returns(Map.SkeldSecurity);
		Mock<Transform> secTrans = new(IntPtr.Zero);
		secTrans.SetupGet(t => t.position).Returns(new Vector3(0.5f, 0.0f, 0.0f));
		Mock<SystemConsole> secConsole = new(IntPtr.Zero);
		secConsole.SetupGet(c => c.gameObject).Returns(secGo.Object);
		secConsole.SetupGet(c => c.transform).Returns(secTrans.Object);

		Mock<MockObjectFindObjectsOfTypeHelper3> findHelper = new();
		findHelper.Setup(h => h.Invoke<SystemConsole>()).Returns(new Il2CppReferenceArray<SystemConsole>([secConsole.Object]));
		findHelper.Setup(h => h.Invoke<MapConsole>()).Returns(new Il2CppReferenceArray<MapConsole>(0));
		MockObjectFindObjectsOfTypeHelper3.Instance = findHelper.Object;

		// Act
		bool canUse = role.IsAbilityUse();

		// Assert
		Assert.True(canUse);
		Assert.Equal(SystemConsoleType.SecurityCamera, (SystemConsoleType)consoleField.GetValue(role)!);
	}

	[Fact]
	public void IsAbilityUse_WhenAllPosEmptyAndNoConsolesExist_ReturnsFalse()
	{
		// Arrange
		Glitch role = createInitializedGlitch();
		setMapId(0);

		Mock<MockObjectFindObjectsOfTypeHelper3> findHelper = new();
		findHelper.Setup(h => h.Invoke<SystemConsole>()).Returns(new Il2CppReferenceArray<SystemConsole>(0));
		findHelper.Setup(h => h.Invoke<MapConsole>()).Returns(new Il2CppReferenceArray<MapConsole>(0));
		MockObjectFindObjectsOfTypeHelper3.Instance = findHelper.Object;

		// Act
		bool canUse = role.IsAbilityUse();

		// Assert
		Assert.False(canUse);
	}

	private static void setMapId(byte mapId)
	{
		Mock<IGameOptions> opts = new(IntPtr.Zero);
		opts.Setup(o => o.GetByte(ByteOptionNames.MapId)).Returns(mapId);
		Mock<GameOptionsManager> mgr = new(IntPtr.Zero);
		mgr.SetupGet(m => m.CurrentGameOptions).Returns(opts.Object);
		Mock<MockGameOptionsManagerget_InstanceHelper> optHelper = new();
		optHelper.Setup(h => h.Invoke()).Returns(mgr.Object);
		MockGameOptionsManagerget_InstanceHelper.Instance = optHelper.Object;
	}

	private static Glitch createInitializedGlitch()
	{
		Glitch role = new();
		role.CreateRoleAllOption();
		role.Initialize();
		return role;
	}
}
