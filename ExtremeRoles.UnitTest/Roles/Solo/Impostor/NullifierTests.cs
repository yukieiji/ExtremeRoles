using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;

using Hazel;
using Moq;
using MonoMod.RuntimeDetour;
using TMPro;
using UnityEngine;
using Xunit;

using ExtremeRoles.Module.CustomMonoBehaviour;
using ExtremeRoles.Module.Interface;
using ExtremeRoles.Module.SystemType;
using ExtremeRoles.Module.SystemType.Roles;
using ExtremeRoles.Roles;
using ExtremeRoles.Roles.API;
using ExtremeRoles.Roles.Solo.Crewmate;
using ExtremeRoles.Roles.Solo.Impostor.Nullifier;
using ExtremeRoles.Roles.Solo.Neutral;

#nullable enable

namespace ExtremeRoles.UnitTest.Roles.Solo.Impostor;

[Collection(nameof(MockSetupHelper.SetupUnityCommonMocks))]
public sealed class NullifierTests : IDisposable
{
	private sealed class MockUnityObjectFactory : IUnityObjectFactory
	{
		public GameObject CreateGameObject(string name)
		{
			Mock<GameObject> mockGo = new(IntPtr.Zero);
			Mock<Transform> mockTrans = new(IntPtr.Zero);
			Mock<SpriteRenderer> mockSr = new(IntPtr.Zero);

			mockGo.SetupGet(g => g.transform).Returns(mockTrans.Object);
			mockSr.SetupProperty(s => s.sprite);
			mockSr.SetupProperty(s => s.color, Color.white);
			mockGo.Setup(g => g.AddComponent<SpriteRenderer>()).Returns(mockSr.Object);
			mockGo.Setup(g => g.AddComponent(It.IsAny<Il2CppSystem.Type>())).Returns(mockSr.Object);

			return mockGo.Object;
		}

		public Sprite LoadRoleSprite(ExtremeRoleId roleId) => new Mock<Sprite>(IntPtr.Zero).Object;
		public Sprite LoadRoleSprite(ExtremeRoleId roleId, string img) => new Mock<Sprite>(IntPtr.Zero).Object;
		public Material CreateSpriteMaterial() => new Mock<Material>(IntPtr.Zero).Object;
		public Vector3 CreateMapPos(Vector2 target, float offset = 1000.0f) => new Vector3(target.x, target.y, target.y / offset);
		public Mesh CreateMesh() => new Mock<Mesh>(IntPtr.Zero).Object;
	}

	private sealed class TestLiberalRole : SingleRoleBase
	{
		public TestLiberalRole() : base(RoleArgs.BuildLiberalDove(ExtremeRoleId.Dove))
		{
		}

		protected override void CreateSpecificOption(ExtremeRoles.Module.CustomOption.Factory.AutoParentSetOptionCategoryFactory factory)
		{
		}

		protected override void RoleSpecificInit()
		{
		}
	}

	private delegate ExtremeConsole CreateConsoleObjDelegate(ExtremeConsoleSystem self, Vector3 pos, string? name);
	private delegate GameObject ComponentOrig(Component self);
	private delegate GameObject ComponentGetGameObjectDelegate(ComponentOrig orig, Component self);
	private delegate Transform ComponentTransOrig(Component self);
	private delegate Transform ComponentGetTransformDelegate(ComponentTransOrig orig, Component self);
	private delegate Transform GameObjectTransOrig(GameObject self);
	private delegate Transform GameObjectGetTransformDelegate(GameObjectTransOrig orig, GameObject self);

	private static readonly FieldInfo? cachedPtrField = typeof(UnityEngine.Object)
		.GetField("m_CachedPtr", BindingFlags.NonPublic | BindingFlags.Instance);
	private static readonly Dictionary<IntPtr, (GameObject go, Transform trans)> consoleObjects = [];

	private readonly RoleTestContext context;
	private readonly MockUnityObjectFactory mockFactory;
	private readonly List<byte> rpcCommands = [];
	private readonly List<float> rpcFloats = [];
	private readonly List<int> rpcPackedInts = [];
	private Hook? createConsoleObjHook;
	private Hook? compGetGameObjectHook;
	private Hook? compGetTransformHook;
	private Hook? goGetTransformHook;

	public NullifierTests()
	{
		this.context = new RoleTestContext();
		this.mockFactory = new MockUnityObjectFactory();
		try
		{
			this.context.EnsureShipState();
			this.context.AddCachedRoleSpriteBundle(ExtremeRoleId.Nullifier);
			cachedPtrField?.SetValue(this.context.LocalPlayerMock.Object, (IntPtr)1);
			cachedPtrField?.SetValue(this.context.LocalPlayerInfoMock.Object, (IntPtr)1);
			Mock<MessageWriter> dummyRpcWriter = new(IntPtr.Zero);
			dummyRpcWriter.Setup(w => w.Write(It.IsAny<float>())).Callback((float f) => this.rpcFloats.Add(f));
			dummyRpcWriter.Setup(w => w.WritePacked(It.IsAny<int>())).Callback((int i) => this.rpcPackedInts.Add(i));
			this.context.ClientMock
				.Setup(c => c.StartRpcImmediately(It.IsAny<uint>(), It.IsAny<byte>(), It.IsAny<SendOption>(), It.IsAny<int>()))
				.Callback((uint _, byte cmd, SendOption _, int _) => this.rpcCommands.Add(cmd))
				.Returns(dummyRpcWriter.Object);

			NullifierSystem system = new(
				2.5f,
				10,
				10.0f,
				NullifierTargetTeam.AllImpostorOther,
				this.mockFactory);
			ExtremeSystemTypeManager.Instance.TryAdd(ExtremeSystemType.NullifierSystem, system);

			MethodInfo compGetGameObjectMethod = typeof(Component).GetProperty(nameof(Component.gameObject))!.GetGetMethod()!;
			this.compGetGameObjectHook = new Hook(
				compGetGameObjectMethod,
				new ComponentGetGameObjectDelegate((_, self) =>
				{
					if (self != null && cachedPtrField != null)
					{
						object? val = cachedPtrField.GetValue(self);
						if (val is IntPtr ptr && consoleObjects.TryGetValue(ptr, out var tuple))
						{
							return tuple.go;
						}
					}
					foreach (var (_, value) in consoleObjects)
					{
						return value.go;
					}
					return null!;
				}));

			MethodInfo compGetTransformMethod = typeof(Component).GetProperty(nameof(Component.transform))!.GetGetMethod()!;
			this.compGetTransformHook = new Hook(
				compGetTransformMethod,
				new ComponentGetTransformDelegate((_, self) =>
				{
					if (self != null && cachedPtrField != null)
					{
						object? val = cachedPtrField.GetValue(self);
						if (val is IntPtr ptr && consoleObjects.TryGetValue(ptr, out var tuple))
						{
							return tuple.trans;
						}
					}
					return null!;
				}));

			MethodInfo goGetTransformMethod = typeof(GameObject).GetProperty(nameof(GameObject.transform))!.GetGetMethod()!;
			this.goGetTransformHook = new Hook(
				goGetTransformMethod,
				new GameObjectGetTransformDelegate((_, self) =>
				{
					if (self != null && cachedPtrField != null)
					{
						object? val = cachedPtrField.GetValue(self);
						if (val is IntPtr ptr && consoleObjects.TryGetValue(ptr, out var tuple))
						{
							return tuple.trans;
						}
					}
					return null!;
				}));

			MethodInfo targetMethod = typeof(ExtremeConsoleSystem).GetMethod(
				nameof(ExtremeConsoleSystem.CreateConsoleObj),
				[typeof(Vector3), typeof(string)])!;
			this.createConsoleObjHook = new Hook(
				targetMethod,
				new CreateConsoleObjDelegate((_, pos, _) =>
				{
					Mock<GameObject> mockGo = new(IntPtr.Zero);
					Mock<Transform> mockTrans = new(IntPtr.Zero);
					mockTrans.SetupGet(t => t.position).Returns(pos);
					mockTrans.SetupProperty(t => t.localScale);
					mockGo.SetupGet(g => g.transform).Returns(mockTrans.Object);

					ExtremeConsole console = (ExtremeConsole)System.Runtime.CompilerServices.RuntimeHelpers.GetUninitializedObject(typeof(ExtremeConsole));
					IntPtr ptr = (IntPtr)100;
					cachedPtrField?.SetValue(console, ptr);
					cachedPtrField?.SetValue(mockGo.Object, ptr);
					consoleObjects[ptr] = (mockGo.Object, mockTrans.Object);

					Mock<CircleCollider2D> mockCollider = new(IntPtr.Zero);
					mockCollider.SetupProperty(c => c.isTrigger);
					mockCollider.SetupProperty(c => c.radius);
					mockGo.Setup(g => g.AddComponent<CircleCollider2D>()).Returns(mockCollider.Object);

					return console;
				}));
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
			this.createConsoleObjHook?.Dispose();
			this.createConsoleObjHook = null;
			this.compGetGameObjectHook?.Dispose();
			this.compGetGameObjectHook = null;
			this.compGetTransformHook?.Dispose();
			this.compGetTransformHook = null;
			this.goGetTransformHook?.Dispose();
			this.goGetTransformHook = null;
		}
		finally
		{
			consoleObjects.Clear();
			this.context.Dispose();
		}
	}

	[Fact]
	public void Initialize_RegistersNullifierRoleAndImpostorTeam()
	{
		// Arrange
		NullifierRole role = new();
		role.CreateRoleAllOption();

		// Act
		role.Initialize();

		// Assert
		Assert.Equal(ExtremeRoleId.Nullifier, role.Core.Id);
		Assert.True(role.IsImpostor());
	}

	[Fact]
	public void CreateAbility_InitializesButtonAndIsAbilityUseReflectsCanMove()
	{
		// Arrange
		NullifierRole role = createInitializedRole(1);
		this.context.LocalPlayerMock.SetupGet(p => p.CanMove).Returns(true);

		// Act
		role.CreateAbility();

		// Assert
		Assert.NotNull(role.Button);
		Assert.True(role.IsAbilityUse());
	}

	[Fact]
	public void CheckAbility_WhenPlayerStaysAtCastOrigin_ReturnsTrue()
	{
		// Arrange
		NullifierRole role = createInitializedRole(1);
		this.context.LocalPlayerMock.Setup(p => p.GetTruePosition()).Returns(new Vector2(2f, 3f));
		role.UseAbility();

		// Act
		bool canContinue = role.CheckAbility();

		// Assert
		Assert.True(canContinue);
	}

	[Fact]
	public void CheckAbility_WhenPlayerMovesFromCastOrigin_ReturnsFalse()
	{
		// Arrange
		NullifierRole role = createInitializedRole(1);
		this.context.LocalPlayerMock.Setup(p => p.GetTruePosition()).Returns(new Vector2(0f, 0f));
		role.UseAbility();
		this.context.LocalPlayerMock.Setup(p => p.GetTruePosition()).Returns(new Vector2(1f, 1f));

		// Act
		bool canContinue = role.CheckAbility();

		// Assert
		Assert.False(canContinue);
	}

	[Fact]
	public void CheckAbility_WhenPlayerDead_ReturnsFalse()
	{
		// Arrange
		NullifierRole role = createInitializedRole(1);
		this.context.LocalPlayerMock.Setup(p => p.GetTruePosition()).Returns(new Vector2(0f, 0f));
		role.UseAbility();
		this.context.LocalPlayerInfoMock.SetupGet(i => i.IsDead).Returns(true);

		// Act
		bool canContinue = role.CheckAbility();

		// Assert
		Assert.False(canContinue);
	}

	[Fact]
	public void CleanUp_WhenAlive_SendsReserveSealRpcWithCastPosition()
	{
		// Arrange
		NullifierRole role = createInitializedRole(1);
		this.context.LocalPlayerMock.Setup(p => p.GetTruePosition()).Returns(new Vector2(3f, 4f));
		this.context.ClientMock.SetupGet(c => c.AmHost).Returns(false);
		role.UseAbility();
		this.rpcCommands.Clear();
		this.rpcFloats.Clear();
		this.context.ResetRpcBuffers();

		// Act
		role.CleanUp();

		// Assert
		Assert.Equal([(byte)RPCOperator.Command.UpdateExtremeSystemType], this.rpcCommands);
		Assert.Contains((byte)NullifierSystem.Ops.ReserveSeal, this.context.LastSentSystemBytes);
		Assert.Equal([3f, 4f], this.context.LastSentSystemFloats);
	}

	[Fact]
	public void CleanUp_WhenDead_SendsNoRpc()
	{
		// Arrange
		NullifierRole role = createInitializedRole(1);
		this.context.LocalPlayerMock.Setup(p => p.GetTruePosition()).Returns(new Vector2(3f, 4f));
		role.UseAbility();
		this.context.LocalPlayerInfoMock.SetupGet(i => i.IsDead).Returns(true);
		this.rpcCommands.Clear();

		// Act
		role.CleanUp();

		// Assert
		Assert.Empty(this.rpcCommands);
	}

	[Fact]
	public void NullifierSystem_ReserveSeal_PlacesAfterMeetingEnd()
	{
		// Arrange
		NullifierSystem system = new(
			2.5f,
			10,
			10.0f,
			NullifierTargetTeam.AllImpostorOther,
			this.mockFactory);
		FieldInfo scheduledField = typeof(NullifierSystem).GetField("scheduledReservations", BindingFlags.NonPublic | BindingFlags.Instance)!;
		FieldInfo placedField = typeof(NullifierSystem).GetField("placedSeals", BindingFlags.NonPublic | BindingFlags.Instance)!;

		// Act
		system.ReserveSeal(new Vector2(1f, 2f), false);
		int scheduledBefore = ((IList)scheduledField.GetValue(system)!).Count;
		int placedBefore = ((IDictionary)placedField.GetValue(system)!).Count;
		system.Reset(ResetTiming.MeetingEnd);

		// Assert
		Assert.Equal(1, scheduledBefore);
		Assert.Equal(0, placedBefore);
		Assert.Empty((IList)scheduledField.GetValue(system)!);
		Assert.Single((IDictionary)placedField.GetValue(system)!);
	}

	[Theory]
	[InlineData(NullifierTargetTeam.AllImpostorOther, "Crew", true)]
	[InlineData(NullifierTargetTeam.AllImpostorOther, "Neutral", true)]
	[InlineData(NullifierTargetTeam.AllImpostorOther, "Liberal", true)]
	[InlineData(NullifierTargetTeam.AllImpostorOther, "Impostor", false)]
	[InlineData(NullifierTargetTeam.CrewmateOnly, "Crew", true)]
	[InlineData(NullifierTargetTeam.CrewmateOnly, "Neutral", false)]
	[InlineData(NullifierTargetTeam.NeutralOnly, "Neutral", true)]
	[InlineData(NullifierTargetTeam.NeutralOnly, "Crew", false)]
	[InlineData(NullifierTargetTeam.LiberalOnly, "Liberal", true)]
	[InlineData(NullifierTargetTeam.LiberalOnly, "Crew", false)]
	[InlineData(NullifierTargetTeam.BothCrewAndNeutral, "Crew", true)]
	[InlineData(NullifierTargetTeam.BothCrewAndNeutral, "Neutral", true)]
	[InlineData(NullifierTargetTeam.BothCrewAndNeutral, "Liberal", false)]
	[InlineData(NullifierTargetTeam.BothCrewAndLiberal, "Crew", true)]
	[InlineData(NullifierTargetTeam.BothCrewAndLiberal, "Liberal", true)]
	[InlineData(NullifierTargetTeam.BothCrewAndLiberal, "Neutral", false)]
	[InlineData(NullifierTargetTeam.BothLiberalAndNeutral, "Liberal", true)]
	[InlineData(NullifierTargetTeam.BothLiberalAndNeutral, "Neutral", true)]
	[InlineData(NullifierTargetTeam.BothLiberalAndNeutral, "Crew", false)]
	public void NullifierSystem_IsTargetPlayer_RespectsTargetTeamMatrix(
		NullifierTargetTeam targetTeam,
		string playerTeam,
		bool expected)
	{
		// Arrange
		NullifierSystem system = new(2.5f, 10, 10.0f, targetTeam, this.mockFactory);
		ExtremeRoleManager.GameRole[1] = createRoleForTeam(playerTeam);

		// Act
		bool isTarget = system.IsTargetPlayer(this.context.LocalPlayerMock.Object);

		// Assert
		Assert.Equal(expected, isTarget);
	}

	[Fact]
	public void NullifierSystem_Deteriorate_LocksCrewmateInsideSealAndUnlocksOutside()
	{
		// Arrange
		NullifierSystem system = new(2.5f, 10, 10.0f, NullifierTargetTeam.CrewmateOnly, this.mockFactory);
		ExtremeRoleManager.GameRole[1] = new Sheriff();
		addSealForTest(system, 0, new Vector2(0f, 0f));

		// Act
		this.context.LocalPlayerMock.Setup(p => p.GetTruePosition()).Returns(new Vector2(0f, 0f));
		system.Deteriorate(0.1f);
		bool lockedInside = ButtonLockSystem.IsAbilityButtonLock();
		this.context.LocalPlayerMock.Setup(p => p.GetTruePosition()).Returns(new Vector2(50f, 50f));
		system.Deteriorate(0.1f);
		bool lockedOutside = ButtonLockSystem.IsAbilityButtonLock();

		// Assert
		Assert.True(lockedInside);
		Assert.False(lockedOutside);
	}

	[Fact]
	public void NullifierSystem_Deteriorate_DoesNotLockImpostor()
	{
		// Arrange
		NullifierSystem system = new(2.5f, 10, 10.0f, NullifierTargetTeam.AllImpostorOther, this.mockFactory);
		createInitializedRole(1);
		addSealForTest(system, 0, new Vector2(0f, 0f));
		this.context.LocalPlayerMock.Setup(p => p.GetTruePosition()).Returns(new Vector2(0f, 0f));

		// Act
		system.Deteriorate(0.1f);

		// Assert
		Assert.False(ButtonLockSystem.IsAbilityButtonLock());
	}

	[Fact]
	public void NullifierConsoleBehavior_UseAndUpdateTimer_RestoresAfterRestoreTime()
	{
		// Arrange
		Mock<TextMeshPro> mockText = createTextMock();
		NullifierSystem.NullifierConsoleBehavior behavior = new(0, 10, mockText.Object);
		FieldInfo remainingClicksField = typeof(NullifierSystem.NullifierConsoleBehavior).GetField("remainingClicks", BindingFlags.NonPublic | BindingFlags.Instance)!;

		// Act
		behavior.Use();
		int afterUse = (int)remainingClicksField.GetValue(behavior)!;
		behavior.UpdateTimer(5.0f, 10.0f);
		int afterHalfTime = (int)remainingClicksField.GetValue(behavior)!;
		behavior.UpdateTimer(5.0f, 10.0f);
		int afterFullTime = (int)remainingClicksField.GetValue(behavior)!;

		// Assert
		Assert.Equal(9, afterUse);
		Assert.Equal(9, afterHalfTime);
		Assert.Equal(10, afterFullTime);
	}

	[Fact]
	public void NullifierConsoleBehavior_UseOnLastClick_SendsDestroySealRpc()
	{
		// Arrange
		Mock<TextMeshPro> mockText = createTextMock();
		NullifierSystem.NullifierConsoleBehavior behavior = new(3, 1, mockText.Object);
		this.rpcCommands.Clear();
		this.rpcPackedInts.Clear();
		this.context.ResetRpcBuffers();

		// Act
		behavior.Use();

		// Assert
		Assert.Equal([(byte)RPCOperator.Command.UpdateExtremeSystemType], this.rpcCommands);
		Assert.Contains((byte)NullifierSystem.Ops.DestroySeal, this.context.LastSentSystemBytes);
		Assert.Equal([3], this.context.LastSentSystemPackedInts);
	}

	private static NullifierRole createInitializedRole(byte playerId)
	{
		NullifierRole role = new();
		role.CreateRoleAllOption();
		role.Initialize();
		ExtremeRoleManager.GameRole[playerId] = role;
		return role;
	}

	private static SingleRoleBase createRoleForTeam(string team)
	{
		return team switch
		{
			"Crew" => new Sheriff(),
			"Neutral" => new Alice(),
			"Liberal" => new TestLiberalRole(),
			"Impostor" => new NullifierRole(),
			_ => throw new ArgumentOutOfRangeException(nameof(team), team, "Unsupported team"),
		};
	}

	private static Mock<TextMeshPro> createTextMock()
	{
		Mock<TextMeshPro> mockText = new(IntPtr.Zero);
		Mock<GameObject> mockTextGo = new(IntPtr.Zero);
		mockText.SetupGet(t => t.gameObject).Returns(mockTextGo.Object);
		mockText.SetupProperty(t => t.text);
		return mockText;
	}

	private static void addSealForTest(NullifierSystem system, int id, Vector2 pos)
	{
		Mock<TextMeshPro> mockText = createTextMock();
		NullifierSystem.NullifierConsoleBehavior behavior = new(id, 10, mockText.Object);

		Mock<GameObject> mockGo = new(IntPtr.Zero);
		Mock<Transform> mockTrans = new(IntPtr.Zero);
		mockTrans.SetupGet(t => t.position).Returns(new Vector3(pos.x, pos.y, 0f));
		mockGo.SetupGet(g => g.transform).Returns(mockTrans.Object);

		NullifierSystem.SealCircle sealCircle = new(behavior, mockGo.Object);
		FieldInfo placedSealsField = typeof(NullifierSystem).GetField("placedSeals", BindingFlags.NonPublic | BindingFlags.Instance)!;
		IDictionary placedSeals = (IDictionary)placedSealsField.GetValue(system)!;
		placedSeals[id] = sealCircle;
	}
}
