using TMPro;
using UnityEngine;

#nullable enable

namespace ExtremeRoles.Module.SystemType;

public static class WorldConsoleTextFactory
{
	public static TextMeshPro Create(
		Transform parent,
		Vector3 localPosition,
		Vector3 localScale,
		float fontSize)
	{
		TextMeshPro template = AmongUsClient.Instance.PlayerPrefab.cosmetics.nameText;
		TextMeshPro textObj = Object.Instantiate(template, parent, false);

		textObj.gameObject.SetActive(true);
		textObj.gameObject.layer = template.gameObject.layer;
		textObj.sortingLayerID = template.sortingLayerID;
		textObj.sortingOrder = template.sortingOrder;
		textObj.transform.localPosition = localPosition;
		textObj.transform.localScale = localScale;
		textObj.alignment = TextAlignmentOptions.Center;
		textObj.color = Color.white;
		textObj.enableAutoSizing = false;
		textObj.enableWordWrapping = false;
		textObj.fontStyle = FontStyles.Bold;
		textObj.fontSize = fontSize;
		textObj.fontSizeMin = fontSize;
		textObj.fontSizeMax = fontSize;
		return textObj;
	}
}
