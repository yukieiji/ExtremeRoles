using System.Collections.Generic;

using ExtremeRoles.DebugApi.Handlers;
using Xunit;

namespace ExtremeRoles.DebugApi.UnitTest.Handlers;

public sealed class ActionRequestValidatorsTests
{
	[Theory]
	[InlineData(null)]
	[InlineData(0.0f)]
	[InlineData(5.0f)]
	public void TryValidateAbilityCooldown_ValidValue_ReturnsTrue(float? cooldown)
	{
		// Arrange
		float? input = cooldown;

		// Act
		bool ok = ActionRequestValidators.TryValidateAbilityCooldown(input, out string error);

		// Assert
		Assert.True(ok);
		Assert.Equal(string.Empty, error);
	}

	[Theory]
	[InlineData(-0.1f)]
	[InlineData(float.NaN)]
	public void TryValidateAbilityCooldown_InvalidValue_ReturnsFalse(float cooldown)
	{
		// Arrange
		float? input = cooldown;

		// Act
		bool ok = ActionRequestValidators.TryValidateAbilityCooldown(input, out string error);

		// Assert
		Assert.False(ok);
		Assert.NotEmpty(error);
	}

	[Theory]
	[InlineData(1.0f, -2.0f, true)]
	[InlineData(float.NaN, 0.0f, false)]
	[InlineData(0.0f, float.PositiveInfinity, false)]
	public void TryValidateTeleportCoordinates_ReturnsExpectedResult(float x, float y, bool expected)
	{
		// Arrange
		float targetX = x;
		float targetY = y;

		// Act
		bool ok = ActionRequestValidators.TryValidateTeleportCoordinates(targetX, targetY, out string _);

		// Assert
		Assert.Equal(expected, ok);
	}

	[Theory]
	[InlineData(true, null, true)]
	[InlineData(false, 5u, true)]
	[InlineData(false, null, false)]
	public void TryValidateTaskAction_ReturnsExpectedResult(bool completeAll, uint? taskId, bool expected)
	{
		// Arrange
		bool isCompleteAll = completeAll;
		uint? targetTaskId = taskId;

		// Act
		bool ok = ActionRequestValidators.TryValidateTaskAction(isCompleteAll, targetTaskId, out string _);

		// Assert
		Assert.Equal(expected, ok);
	}

	[Theory]
	[InlineData(null, null, "Enter", 0)]
	[InlineData("enter", 1, "Enter", 1)]
	[InlineData("exit", 2, "Exit", 2)]
	public void TryValidateVentAction_ValidActionAndVent_ReturnsTrue(
		string? rawAction,
		int? ventId,
		string expectedOperationName,
		int expectedVentId)
	{
		// Arrange
		var vents = new HashSet<int> { 0, 1, 2 };

		// Act
		bool ok = ActionRequestValidators.TryValidateVentAction(
			rawAction,
			ventId,
			vents,
			out VentOperation operation,
			out int resolvedVentId,
			out bool isNotFound,
			out string error);
		string actualOperationName = operation.ToString();

		// Assert
		Assert.True(ok);
		Assert.False(isNotFound);
		Assert.Equal(string.Empty, error);
		Assert.Equal(expectedOperationName, actualOperationName);
		Assert.Equal(expectedVentId, resolvedVentId);
	}

	[Fact]
	public void TryValidateVentAction_UnknownAction_ReturnsBadRequest()
	{
		// Arrange
		var vents = new HashSet<int> { 0, 1, 2 };

		// Act
		bool ok = ActionRequestValidators.TryValidateVentAction(
			"jump",
			0,
			vents,
			out VentOperation _,
			out int _,
			out bool isNotFound,
			out string error);

		// Assert
		Assert.False(ok);
		Assert.False(isNotFound);
		Assert.NotEmpty(error);
	}

	[Fact]
	public void TryValidateVentAction_MissingVentId_ReturnsNotFound()
	{
		// Arrange
		var vents = new HashSet<int> { 0, 1 };

		// Act
		bool ok = ActionRequestValidators.TryValidateVentAction(
			"enter",
			99,
			vents,
			out VentOperation _,
			out int _,
			out bool isNotFound,
			out string error);

		// Assert
		Assert.False(ok);
		Assert.True(isNotFound);
		Assert.Contains("99", error);
	}

	[Theory]
	[InlineData("repair_all", false, true, "RepairAll")]
	[InlineData("trigger", true, true, "Trigger")]
	[InlineData("trigger", false, false, "Trigger")]
	[InlineData("repair", true, false, "RepairAll")]
	public void TryValidateSabotageAction_ReturnsExpectedResult(
		string action,
		bool hasSystemType,
		bool expectedOk,
		string expectedOpName)
	{
		// Arrange
		string rawAction = action;

		// Act
		bool ok = ActionRequestValidators.TryValidateSabotageAction(
			rawAction,
			hasSystemType,
			out SabotageOperation op,
			out string _);
		string actualOpName = op.ToString();

		// Assert
		Assert.Equal(expectedOk, ok);
		Assert.Equal(expectedOpName, actualOpName);
	}

	[Fact]
	public void TryValidateSpawnDummies_DefaultPrefixAndNullCount_UsesBotUnderscoreAndOne()
	{
		// Arrange
		int? count = null;

		// Act
		bool ok = ActionRequestValidators.TryValidateSpawnDummies(
			count,
			null,
			null,
			1,
			15,
			out ValidatedSpawnPlan plan,
			out string error);

		// Assert
		Assert.True(ok);
		Assert.Equal(string.Empty, error);
		Assert.Equal(["Bot_0"], plan.Names);
	}

	[Fact]
	public void TryValidateSpawnDummies_CustomPrefixAndCount_GeneratesExpectedNames()
	{
		// Arrange
		int count = 2;

		// Act
		bool ok = ActionRequestValidators.TryValidateSpawnDummies(
			count,
			"Test_",
			null,
			1,
			15,
			out ValidatedSpawnPlan plan,
			out string error);

		// Assert
		Assert.True(ok);
		Assert.Equal(string.Empty, error);
		Assert.Equal(["Test_0", "Test_1"], plan.Names);
	}

	[Fact]
	public void TryValidateSpawnDummies_ValidNames_ReturnsProvidedNames()
	{
		// Arrange
		string[] names = ["Alice", "Bob"];

		// Act
		bool ok = ActionRequestValidators.TryValidateSpawnDummies(
			null,
			null,
			names,
			1,
			15,
			out ValidatedSpawnPlan plan,
			out string error);

		// Assert
		Assert.True(ok);
		Assert.Equal(string.Empty, error);
		Assert.Equal(["Alice", "Bob"], plan.Names);
	}

	[Fact]
	public void TryValidateSpawnDummies_EmptyNamesList_ReturnsFalse()
	{
		// Arrange
		string[] names = [];

		// Act
		bool ok = ActionRequestValidators.TryValidateSpawnDummies(
			null,
			null,
			names,
			1,
			15,
			out ValidatedSpawnPlan _,
			out string error);

		// Assert
		Assert.False(ok);
		Assert.NotEmpty(error);
	}

	[Fact]
	public void TryValidateSpawnDummies_NamesExceedCapacity_ReturnsFalse()
	{
		// Arrange
		string[] names = ["A", "B", "C"];

		// Act
		bool ok = ActionRequestValidators.TryValidateSpawnDummies(
			null,
			null,
			names,
			13,
			15,
			out ValidatedSpawnPlan _,
			out string error);

		// Assert
		Assert.False(ok);
		Assert.NotEmpty(error);
	}

	[Fact]
	public void TryValidateSpawnDummies_LobbyFull_ReturnsFalse()
	{
		// Arrange
		int currentPlayers = 15;

		// Act
		bool ok = ActionRequestValidators.TryValidateSpawnDummies(
			1,
			null,
			null,
			currentPlayers,
			15,
			out ValidatedSpawnPlan _,
			out string error);

		// Assert
		Assert.False(ok);
		Assert.NotEmpty(error);
	}

	[Theory]
	[InlineData(0, 1, 15)]
	[InlineData(-1, 1, 15)]
	[InlineData(5, 12, 15)]
	public void TryValidateSpawnDummies_InvalidCountOrCapacity_ReturnsFalse(
		int count,
		int currentPlayers,
		int maxPlayers)
	{
		// Arrange
		int requestedCount = count;

		// Act
		bool ok = ActionRequestValidators.TryValidateSpawnDummies(
			requestedCount,
			null,
			null,
			currentPlayers,
			maxPlayers,
			out ValidatedSpawnPlan _,
			out string error);

		// Assert
		Assert.False(ok);
		Assert.NotEmpty(error);
	}

	[Fact]
	public void TryValidateSpawnDummies_BlankNameElement_ReturnsFalse()
	{
		// Arrange
		string[] names = ["Alice", " "];

		// Act
		bool ok = ActionRequestValidators.TryValidateSpawnDummies(
			null,
			null,
			names,
			1,
			15,
			out ValidatedSpawnPlan _,
			out string error);

		// Assert
		Assert.False(ok);
		Assert.NotEmpty(error);
	}

	[Theory]
	[InlineData(null, 5, true, 5)]
	[InlineData("2", 5, true, 2)]
	[InlineData("invalid", 5, false, 5)]
	public void TryParseOptionalPlayerId_ReturnsExpectedResult(
		string? query,
		byte defaultId,
		bool expectedOk,
		byte expectedId)
	{
		// Arrange
		string? rawQuery = query;

		// Act
		bool ok = ActionRequestValidators.TryParseOptionalPlayerId(
			rawQuery,
			defaultId,
			out byte playerId,
			out string _);

		// Assert
		Assert.Equal(expectedOk, ok);
		Assert.Equal(expectedId, playerId);
	}
}
