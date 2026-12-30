namespace ExtremeRoles.Roles.API.Interface;

public interface IRoleWinState
{
    public bool IsWin { get; }

    public void SetWin();
}
