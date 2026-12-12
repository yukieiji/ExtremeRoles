using HarmonyLib;
using AmongUs.GameOptions;

using ExtremeRoles.GameMode;
using ExtremeRoles.GameMode.RoleSelector;
using ExtremeRoles.Module.RoleAssign;
using ExtremeRoles.Roles;
using ExtremeRoles.Roles.API.Extension.State;

using ExtremeRoles.Performance;
using ExtremeRoles.Module.SystemType;
using ExtremeRoles.Module.CustomOption.OLDS;

namespace ExtremeRoles.Patches;

[HarmonyPatch(typeof(KeyboardJoystick), nameof(KeyboardJoystick.Update))]
public static class KeyboardJoystickPatch
{
    public static void Postfix()
    {
        if (AmongUsClient.Instance == null || PlayerControl.LocalPlayer == null)
        { return; }

        if (ExtremeGameModeManager.Instance.RoleSelector.CanUseXion &&
            OptionManager.Instance.TryGetCategory(
				OptionTab.GeneralTab,
				ExtremeRoleManager.GetRoleGroupId(ExtremeRoleId.Xion),
				out var cate) &&
			cate.TryGetValue(XionOption.UseXion, out bool xionEnable) && xionEnable &&
            !ExtremeRolesPlugin.DebugMode.Value)
        {
            Roles.Solo.Host.Xion.SpecialKeyShortCut();
        }

		InfoOverlay.Instance.Update();

        // キルとベントボタン
        if (!GameProgressSystem.IsTaskPhase)
		{
			return;
		}

        var role = ExtremeRoleManager.GetLocalPlayerRole();

        if (role.IsImpostor())
		{
			return;
		}

        var player = KeyboardJoystick.player;
        var hudManager = HudManager.Instance;

        if (player.GetButtonDown(8) && role.CanKill())
        {
            hudManager.KillButton.DoClick();
        }

        if (player.GetButtonDown(50) && role.CanUseVent())
        {
            if (role.TryGetVanillaRoleId(out RoleTypes roleId))
            {
                if (roleId != RoleTypes.Engineer ||
                    ExtremeGameModeManager.Instance.ShipOption.Vent.EngineerUseImpostorVent)
                {
                    hudManager.ImpostorVentButton.DoClick();
                }
            }
            else
            {
                hudManager.ImpostorVentButton.DoClick();
            }
        }
#if DEBUG
		ExtremeRoles.Patches.DebugPatch.DebugTool.Postfix();
#endif
	}
}
