using System;
using Unity.Behavior;
using Unity.Properties;

namespace CatQuarium.Shop.Customers.Nodes
{
    /// Customer graph node: wait for fish.
    [Serializable, GeneratePropertyBag]
    [NodeDescription(name: "Wait for fish", story: "Wait for fish", category: "Action/Customer",
        id: "834f52a507b1ca32784b63df878eeaa4")]
    public partial class WaitForFishAction : CustomerAction
    {
        protected override Progress Begin(Customer customer)
        {
            return customer.BeginWaitForFish();
        }

        protected override Progress Tick(Customer customer)
        {
            return customer.TickWaitForFish();
        }
    }
}
