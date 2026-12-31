using ExtremeRoles.Roles.API;

#nullable enable

namespace ExtremeRoles.Roles.Combination.Broker;

public sealed class BrokerManager : FlexibleCombinationRoleManagerBase
{
	public BrokerManager() : base(
		CombinationRoleType.Broker,
		new BrokerRole(),
		2,
		false)
	{
	}
}
