using System;
using UnityEngine;

namespace ExtremeRoles.Resources;

#nullable enable

public interface IResourcesProvider
{
	public Sprite LoadSprite(string objName);
	public Sprite LoadButtonIcon<TEnum>(TEnum id) where TEnum : Enum;
	public Sprite LoadButtonIcon<TEnum>(TEnum id, string iconName) where TEnum : Enum;
	public Sprite LoadRoleSprite<TEnum>(TEnum id, string imageName) where TEnum : Enum;
}

public class DefaultResourcesProvider : IResourcesProvider
{
	public Sprite LoadSprite(string objName)
		=> UnityObjectLoader.LoadFromResources<Sprite>(objName);


	public Sprite LoadButtonIcon<TEnum>(TEnum id) where TEnum : Enum
		=> UnityObjectLoader.LoadFromResources(id);

	public Sprite LoadButtonIcon<TEnum>(TEnum id, string iconName) where TEnum : Enum
		=> UnityObjectLoader.LoadFromButtonIcon(id, iconName);

	public Sprite LoadRoleSprite<TEnum>(TEnum id, string imageName) where TEnum : Enum
		=> UnityObjectLoader.LoadFromResources<Sprite, TEnum>(id, imageName);
}
