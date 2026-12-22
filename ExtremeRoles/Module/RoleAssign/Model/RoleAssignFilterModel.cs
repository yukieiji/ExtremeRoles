using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.Serialization;
using System.Text;

using AmongUs.GameOptions;
using BepInEx.Configuration;
using ExtremeRoles.GameMode;
using ExtremeRoles.Roles;


#nullable enable

namespace ExtremeRoles.Module.RoleAssign.Model;

public sealed class RoleAssignFilterModel(ConfigEntry<string> config)
{
	public ConfigEntry<string> Config { get; } = config;

	public Dictionary<Guid, RoleFilterSetData> FilterSet { get; } = new Dictionary<Guid, RoleFilterSetData>();

	public List<RoleAssignFilterId> Id { get; } = new List<RoleAssignFilterId>();

	private GameModes? curGameMode = null;

	private const string versionV1 = "v1";
	private const string versionV2 = "v2";

	private const char splitChar = '|';

	public void Initialize()
	{
		if (this.curGameMode is not null &&
			this.curGameMode == ExtremeGameModeManager.Instance.CurrentGameMode)
		{
			return;
		}

		this.Id.Clear();

		var roleSelector = ExtremeGameModeManager.Instance.RoleSelector;

		// リベラルのデフォルト役職
		this.Id.Add(ExtremeRoleId.Leader);
		this.Id.Add(ExtremeRoleId.Dove);
		this.Id.Add(ExtremeRoleId.Militant);

		foreach (var roleId in roleSelector.UseNormalRoleId)
		{
			this.Id.Add(roleId);
		}
		foreach (var roleId in roleSelector.UseCombRoleType)
		{
			this.Id.Add(roleId);
		}
		foreach (var roleId in roleSelector.UseGhostRoleId)
		{
			this.Id.Add(roleId);
		}
		this.curGameMode = ExtremeGameModeManager.Instance.CurrentGameMode;
	}

	public string SerializeToString()
	{
		StringBuilder builder = new StringBuilder();

		foreach (var filter in this.FilterSet.Values)
		{
			RoleFilterDataV2 dto = filter.ToDto();
			DataContractSerializer serializer = new DataContractSerializer(typeof(RoleFilterDataV2));
			using (MemoryStream stream = new MemoryStream())
			{
				serializer.WriteObject(stream, dto);
				byte[] serializedBytes = stream.ToArray();
				string base64String = Convert.ToBase64String(serializedBytes);
				builder.Append(base64String).Append(splitChar);
			}
		}
		string serializeStr = builder.ToString();
		if (serializeStr.EndsWith(splitChar))
		{
			serializeStr = serializeStr.Remove(serializeStr.Length - 1);
		}
		return $"{versionV2}{splitChar}{serializeStr}";
	}

	public void DeserializeFromString(string serializedStr)
	{
		string[] splitedSerializedStr = serializedStr.Split(splitChar);
		if (splitedSerializedStr.Length == 0)
		{
			return;
		}

		string header = splitedSerializedStr[0];
		bool isV2 = header == versionV2;
		bool isV1 = header == versionV1;
		int startIndex = (isV2 || isV1) ? 1 : 0;

		foreach (string encodingFilter in splitedSerializedStr[startIndex..])
		{
			if (string.IsNullOrEmpty(encodingFilter))
			{
				continue;
			}

			byte[] deserializedBytes = Convert.FromBase64String(encodingFilter);
			RoleFilterSetData? model = null;
			using (MemoryStream stream = new MemoryStream(deserializedBytes))
			{
				model = isV2
					? deserializeV2(stream)
					: deserializeLegacy(stream);
			}

			if (model is null)
			{
				continue;
			}

			this.FilterSet.Add(Guid.NewGuid(), model);
		}
	}

	private static RoleFilterSetData? deserializeV2(MemoryStream stream)
	{
		DataContractSerializer serializer = new DataContractSerializer(typeof(RoleFilterDataV2));
		return serializer.ReadObject(stream) is RoleFilterDataV2 legacyModel ? new RoleFilterSetData(legacyModel) : null;
	}

	private static RoleFilterSetData? deserializeLegacy(MemoryStream stream)
	{
		DataContractSerializer serializer = new DataContractSerializer(typeof(RoleFilterData));
		return serializer.ReadObject(stream) is RoleFilterData legacyModel ? new RoleFilterSetData(legacyModel) : null;
	}
}
