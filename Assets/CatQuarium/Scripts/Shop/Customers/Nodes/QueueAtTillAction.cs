using System;
using Unity.Behavior;
using Unity.Properties;

namespace CatQuarium.Shop.Customers.Nodes
{
    /// Customer graph node: queue at till.
    [Serializable, GeneratePropertyBag]
    [NodeDescription(name: "Queue at till", story: "Queue at till", category: "Action/Customer",
        id: "13650985f5c49b37464458276fef57d7")]
    public partial class QueueAtTillAction : CustomerAction
    {
        protected override Progress Begin(Customer customer)
        {
            return customer.BeginQueue();
        }

        protected override Progress Tick(Customer customer)
        {
            return customer.TickQueue();
        }
    }
}
