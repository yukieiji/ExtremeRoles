using System;
using System.Collections;
using System.Reflection;

using Moq;
using TMPro;
using UnityEngine;
using Xunit;

using ExtremeRoles.Roles.Solo.Impostor.Tracer;

#nullable enable

namespace ExtremeRoles.UnitTest.Roles.Solo.Impostor;

[Collection(nameof(MockSetupHelper.SetupUnityCommonMocks))]
public sealed class TracerAbilityTests : IDisposable
{
	private static readonly FieldInfo arrowsField = typeof(TracerAbility)
		.GetField("arrows", BindingFlags.NonPublic | BindingFlags.Instance)!;

	private readonly RoleTestContext context;
	private readonly Mock<ArrowBehaviour> arrowTemplateMock;
	private readonly Mock<GameObject> arrowGoMock;

	public TracerAbilityTests()
	{
		this.context = new RoleTestContext();
		try
		{
			this.arrowTemplateMock = this.context.SetupArrowTemplate();
			this.arrowGoMock = Mock.Get(this.arrowTemplateMock.Object.gameObject);
		}
		catch
		{
			Dispose();
			throw;
		}
	}

	public void Dispose()
	{
		this.context.Dispose();
	}

	[Fact]
	public void Update_WhenNoTargetPlayers_CreatesNoArrows()
	{
		// Arrange
		TracerStatus status = new(10.0f, false, 0.0f, false);
		TracerAbility ability = new(status);

		// Act
		ability.Update(this.context.LocalPlayerMock.Object);

		// Assert
		ICollection? arrows = arrowsField.GetValue(ability) as ICollection;
		Assert.NotNull(arrows);
		Assert.Empty(arrows);
	}

	[Fact]
	public void Update_WhenTargetPlayerIsDead_CreatesNoArrows()
	{
		// Arrange
		TracerStatus status = new(10.0f, false, 0.0f, false);
		var (targetPlayer, _) = RoleTestContext.CreatePlayerMock(2, "DeadTarget", Vector3.zero, true, false);
		status.AddTargetPlayer(targetPlayer.Object);
		TracerAbility ability = new(status);

		// Act
		ability.Update(this.context.LocalPlayerMock.Object);

		// Assert
		ICollection? arrows = arrowsField.GetValue(ability) as ICollection;
		Assert.NotNull(arrows);
		Assert.Empty(arrows);
	}

	[Fact]
	public void Update_WhenTargetPlayerIsAlive_CreatesArrowUpdatesTargetAndDistanceText()
	{
		// Arrange
		TracerStatus status = new(10.0f, false, 0.0f, false);
		var (targetPlayer, _) = RoleTestContext.CreatePlayerMock(2, "AliveTarget", new Vector3(3.0f, 4.0f, 0.0f), false, false);
		status.AddTargetPlayer(targetPlayer.Object);
		TracerAbility ability = new(status);

		// Act
		ability.Update(this.context.LocalPlayerMock.Object);

		// Assert
		ICollection? arrows = arrowsField.GetValue(ability) as ICollection;
		Assert.NotNull(arrows);
		Assert.Single(arrows);
		Assert.Equal(new Vector3(3.0f, 4.0f, 0.0f), this.arrowTemplateMock.Object.target);
		Assert.Contains("5.0", this.context.PopUpBodyMock.Object.text);
		this.arrowGoMock.Verify(g => g.SetActive(true), Times.AtLeastOnce);
	}

	[Fact]
	public void Update_WhenTargetTransitionsLivingToDead_DeactivatesExistingArrow()
	{
		// Arrange
		TracerStatus status = new(10.0f, false, 0.0f, false);
		var (targetPlayer, targetInfo) = RoleTestContext.CreatePlayerMock(2, "Target", new Vector3(3.0f, 4.0f, 0.0f), false, false);
		status.AddTargetPlayer(targetPlayer.Object);
		TracerAbility ability = new(status);
		ability.Update(this.context.LocalPlayerMock.Object);
		this.arrowGoMock.Invocations.Clear();
		targetInfo.SetupGet(i => i.IsDead).Returns(true);

		// Act
		ability.Update(this.context.LocalPlayerMock.Object);

		// Assert
		ICollection? arrows = arrowsField.GetValue(ability) as ICollection;
		Assert.NotNull(arrows);
		Assert.Single(arrows);
		this.arrowGoMock.Verify(g => g.SetActive(false), Times.Once);
	}

	[Fact]
	public void SetActive_FalseAndTrue_PropagateToCreatedArrows()
	{
		// Arrange
		TracerStatus status = new(10.0f, false, 0.0f, false);
		var (targetPlayer, _) = RoleTestContext.CreatePlayerMock(2, "Target", new Vector3(1.0f, 0.0f, 0.0f), false, false);
		status.AddTargetPlayer(targetPlayer.Object);
		TracerAbility ability = new(status);
		ability.Update(this.context.LocalPlayerMock.Object);
		this.arrowGoMock.Invocations.Clear();

		// Act
		ability.SetActive(false);
		ability.SetActive(true);

		// Assert
		this.arrowGoMock.Verify(g => g.SetActive(false), Times.Once);
		this.arrowGoMock.Verify(g => g.SetActive(true), Times.Once);
	}

	[Fact]
	public void CleanUp_WhenArrowsExist_ClearsArrowDictionary()
	{
		// Arrange
		TracerStatus status = new(10.0f, false, 0.0f, false);
		var (targetPlayer, _) = RoleTestContext.CreatePlayerMock(2, "Target", new Vector3(1.0f, 0.0f, 0.0f), false, false);
		status.AddTargetPlayer(targetPlayer.Object);
		TracerAbility ability = new(status);
		ability.Update(this.context.LocalPlayerMock.Object);

		// Act
		ability.CleanUp();

		// Assert
		ICollection? arrows = arrowsField.GetValue(ability) as ICollection;
		Assert.NotNull(arrows);
		Assert.Empty(arrows);
	}
}
