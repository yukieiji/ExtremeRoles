using System;
using System.Collections;
using System.Reflection;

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

	public TracerAbilityTests()
	{
		this.context = new RoleTestContext();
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
	public void SetActive_WhenNoArrows_KeepsArrowsEmpty()
	{
		// Arrange
		TracerStatus status = new(10.0f, false, 0.0f, false);
		TracerAbility ability = new(status);

		// Act
		ability.SetActive(false);

		// Assert
		ICollection? arrows = arrowsField.GetValue(ability) as ICollection;
		Assert.NotNull(arrows);
		Assert.Empty(arrows);
	}

	[Fact]
	public void CleanUp_WhenNoArrows_KeepsArrowsEmpty()
	{
		// Arrange
		TracerStatus status = new(10.0f, false, 0.0f, false);
		TracerAbility ability = new(status);

		// Act
		ability.CleanUp();

		// Assert
		ICollection? arrows = arrowsField.GetValue(ability) as ICollection;
		Assert.NotNull(arrows);
		Assert.Empty(arrows);
	}
}
